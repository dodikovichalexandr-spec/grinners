// ============================================================================
// GRINNERS — СЕТЬ (звезда через хоста, UDP + JSON):
//  • хост-комната живёт на устройстве одного из игроков (порт 7778);
//  • мастер-сервер (Server/master_server.py, порт 7777) хранит список комнат
//    и позволяет искать/входить по коду;
//  • состояния игроков ретранслируются хостом (20 Гц), удалённые аватары
//    интерполируются PlayerNetSync;
//  • эмоции ретранслируются отдельно.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Grinner.Net
{
    [Serializable]
    public class RoomInfo
    {
        public string code = "";
        public string name = "";
        public string hostNick = "";
        public string mapId = "";
        public string hostIp = "";
        public int players;
        public int max = 8;
        public int port = 7778;
    }

    [Serializable]
    public class NetMsg
    {
        public string t;      // тип сообщения
        public string pid;    // id игрока (назначает хост)
        public string from;   // pid отправителя (для ретрансляции)
        public string nick;
        public string looks;  // внешность: body|head|hand|face|eye|grin
        public string code;
        public string name;
        public string host;
        public string map;
        public string mode;
        public string emote;
        public int players;
        public int max;
        public int port;
        public string[] pids;
        public string[] nicks;
        public string[] lookArr;
        public string[] hostsArr;
        public int[] playersArr;
        public float[] s;
    }

    public class NetManager : MonoBehaviour
    {
        public static NetManager I { get; private set; }
        public static bool IsActive => I != null && I.active;
        public static int PlayerCount => I != null ? I.remotes.Count + 1 : 0;
        public static string RoomCode => I != null ? I.roomCode : "";

        /// <summary>(mapId, modeId) — сработало на всех, когда хост нажал «Начать».</summary>
        public static event Action<string, string> RoomStarted;

        /// <summary>Соединение потеряно/закрыто (сообщение для UI).</summary>
        public static event Action<string> RoomDropped;

        const int kHostPort = 7778;
        const float kStateHz = 0.05f;
        const float kTimeoutHost = 6f;    // нет пакетов от клиента (хост выкидывает)
        const float kTimeoutClient = 9f;  // нет пакетов от хоста (клиент уходит)

        bool active;
        bool isHost;
        string roomCode = "";
        string myPid = "me";
        RoomSetup setup;

        UdpClient sock;
        Thread recvThread;
        volatile bool running;
        ConcurrentQueue<(IPEndPoint ep, string json)> inbox = new ConcurrentQueue<(IPEndPoint, string)>();
        IPEndPoint hostEp;

        class Remote
        {
            public string pid, nick, looks;
            public float lastSeen;
            public GameObject go;
            public PlayerNetSync sync;
        }
        readonly Dictionary<string, Remote> remotes = new Dictionary<string, Remote>();
        int pidCounter = 1;

        float regT, lastHostPacket;
        int pidHost = -1; // pid хоста в ретрансляции ("H")

        // async-результат списка комнат
        Action<List<RoomInfo>> pendingListCb;
        List<RoomInfo> pendingListResult;
        bool pendingListDone;

        // ожидание welcome при join
        Action<bool> pendingJoinCb;
        float joinDeadline;

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        // ==================================================================
        // Публичный API (статический — импользуется UI)
        // ==================================================================
        public static void HostBegin(RoomSetup setup, Action<bool> cb)
        {
            if (I == null) return;
            I.StopInternal();
            I.isHost = true;
            I.setup = setup ?? new RoomSetup();
            I.roomCode = GenCode();
            I.myPid = "H";
            try
            {
                int bindPort = I.setup.Port > 0 ? I.setup.Port : kHostPort;
                I.sock = new UdpClient(bindPort);
                I.StartRecv();
                I.active = true;
                I.RegisterMaster(true);
                cb?.Invoke(true);
            }
            catch (Exception e)
            {
                Debug.LogError("[Net] HostBegin: " + e);
                cb?.Invoke(false);
            }
        }

        public static void HostStartGame(string mapId, string modeId)
        {
            var m = I;
            if (m == null || !m.isHost) return;
            m.setup.MapId = mapId;
            m.setup.ModeId = modeId;
            var msg = new NetMsg { t = "start", map = mapId, mode = modeId };
            m.Broadcast(msg);
            // панель ожидания хостит игру локально
            RoomStarted?.Invoke(mapId, modeId);
        }

        public static void JoinByCode(string code, Action<bool> cb)
        {
            var m = Ensure();
            if (m == null) { cb?.Invoke(false); return; }
            m.QueryMasterForCode(code, info =>
            {
                if (info == null)
                {
                    Toast("Комната с кодом " + code + " не найдена");
                    cb?.Invoke(false);
                    return;
                }
                JoinRoom(info, cb);
            });
        }

        public static void JoinAddress(string ip, int port, Action<bool> cb)
        {
            var m = Ensure();
            if (m == null) { cb?.Invoke(false); return; }
            m.JoinInternal(ip, port, "", cb);
        }

        public static void JoinRoom(RoomInfo info, Action<bool> cb)
        {
            var m = Ensure();
            if (m == null || info == null) { cb?.Invoke(false); return; }
            m.roomCode = info.code;
            m.JoinInternal(info.hostIp, info.port > 0 ? info.port : kHostPort, info.code, cb);
        }

        public static void RefreshRoomList(Action<List<RoomInfo>> cb)
        {
            var m = Ensure();
            if (m == null) { cb?.Invoke(new List<RoomInfo>()); return; }
            var p = SaveSystem.Profile;
            string host = p != null && !string.IsNullOrEmpty(p.settings.masterHost) ? p.settings.masterHost : "127.0.0.1";
            int port = p != null ? p.settings.masterPort : 7777;
            m.pendingListCb = cb;
            m.pendingListResult = null;
            m.pendingListDone = false;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var list = new List<RoomInfo>();
                try
                {
                    using (var q = new UdpClient())
                    {
                        q.Client.SendTimeout = 2000;
                        var ep = new IPEndPoint(IPAddress.Parse(host), port);
                        var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new NetMsg { t = "list" }));
                        q.Send(bytes, bytes.Length, ep);
                        var remote = new IPEndPoint(IPAddress.Any, 0);
                        if (q.Client.ReceiveTimeout > 0) { }
                        // ждём ответ до 2.5 c
                        var ar = q.BeginReceive(null, null);
                        if (ar.AsyncWaitHandle.WaitOne(2500) && ar.IsCompleted)
                        {
                            var r = q.EndReceive(ar, ref remote);
                            var msg = JsonUtility.FromJson<NetMsg>(Encoding.UTF8.GetString(r, 0, r.Length));
                            if (msg != null && msg.t == "rooms" && msg.pids != null)
                            {
                                for (int i = 0; i < msg.pids.Length; i++)
                                {
                                    list.Add(new RoomInfo
                                    {
                                        code = msg.pids[i],
                                        name = i < msg.nicks.Length ? msg.nicks[i] : "",
                                        hostNick = msg.hostsArr != null && i < msg.hostsArr.Length ? msg.hostsArr[i] : "",
                                        mapId = msg.lookArr != null && i < msg.lookArr.Length ? msg.lookArr[i] : "",
                                        players = msg.playersArr != null && i < msg.playersArr.Length ? msg.playersArr[i] : 1,
                                        max = 8,
                                        hostIp = remote.Address.ToString(),
                                        port = msg.port > 0 ? msg.port : kHostPort
                                    });
                                }
                            }
                        }
                    }
                }
                catch (Exception e) { Debug.LogWarning("[Net] master list: " + e.Message); }
                m.pendingListResult = list;
                m.pendingListDone = true;
            });
        }

        public static void SendEmote(string id)
        {
            var m = I;
            if (m == null || !m.active) return;
            var msg = new NetMsg { t = "emote", from = m.isHost ? "H" : m.myPid, emote = id };
            if (m.isHost) m.Broadcast(msg);
            else m.SendToHost(msg);
        }

        public void StopInstance() { Stop(); }

        /// <summary>Тик из GrinnerGame.Update — таймауты и регистрация на мастер-сервере.</summary>
        public void Tick(float dt) { TickInternal(dt); }

        public static void Stop()
        {
            I?.StopInternal();
        }

        /// <summary>Вызывается GrinnerGame при старте онлайн-игры.</summary>
        public void Start(RoomSetup s)
        {
            setup = s ?? setup;
            if (!active)
            {
                if (s != null && s.AsHost) HostBegin(s, null);
                return;
            }
            // игра началась — привязываем локальный синк
            EnsureLocalSync();
            if (isHost) BroadcastRoster();
        }

        // ==================================================================
        // Внутреннее
        // ==================================================================
        static NetManager Ensure()
        {
            if (I != null) return I;
            var go = new GameObject("[NetManager]");
            return go.AddComponent<NetManager>();
        }

        static void Toast(string msg)
        {
            if (GrinnerGame.I != null && GrinnerGame.I.Hud != null) GrinnerGame.I.Hud.Toast(msg);
            else Debug.Log("[Net] " + msg);
        }

        void JoinInternal(string ip, int port, string code, Action<bool> cb)
        {
            StopInternal();
            setup = new RoomSetup { AsHost = false, JoinCode = code, HostIP = ip, Port = port };
            try
            {
                sock = new UdpClient(0);
                hostEp = new IPEndPoint(IPAddress.Parse(ip), port);
                StartRecv();
                active = true;
                isHost = false;
                lastHostPacket = Time.time;

                var msg = new NetMsg
                {
                    t = "join",
                    nick = ProfileNick(),
                    looks = ProfileLooks()
                };
                Send(msg);
                pendingJoinCb = cb;
                joinDeadline = Time.time + 6f;
            }
            catch (Exception e)
            {
                Debug.LogError("[Net] Join: " + e);
                sock?.Close();
                sock = null;
                active = false;
                cb?.Invoke(false);
            }
        }

        string ProfileNick()
        {
            var p = SaveSystem.Profile;
            return p != null && !string.IsNullOrEmpty(p.nick) ? p.nick : "Игрок";
        }

        string ProfileLooks()
        {
            var p = SaveSystem.Profile;
            if (p == null) return "#ECEAF4|#ECEAF4|#DCD9E8|#14141C|0|0";
            return string.Join("|", p.bodyColor, p.headColor, p.handColor, p.faceColor,
                p.eyeStyle.ToString(), p.grinStyle.ToString());
        }

        void StartRecv()
        {
            running = true;
            var s = sock;
            recvThread = new Thread(() =>
            {
                var ep = new IPEndPoint(IPAddress.Any, 0);
                while (running)
                {
                    try
                    {
                        var r = s.Receive(ref ep);
                        var json = Encoding.UTF8.GetString(r, 0, r.Length);
                        inbox.Enqueue((ep, json));
                    }
                    catch (Exception)
                    {
                        break; // сокет закрыт — выходим
                    }
                }
            })
            { IsBackground = true, Name = "NetRecv" };
            recvThread.Start();
        }

        void Send(NetMsg msg)
        {
            if (sock == null) return;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
                sock.Send(bytes, bytes.Length, hostEp ?? new IPEndPoint(IPAddress.Loopback, 0));
            }
            catch (Exception e) { Debug.LogWarning("[Net] send: " + e.Message); }
        }

        void SendToHost(NetMsg msg)
        {
            if (sock == null || hostEp == null) return;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
                sock.Send(bytes, bytes.Length, hostEp);
            }
            catch (Exception e) { Debug.LogWarning("[Net] send host: " + e.Message); }
        }

        void Broadcast(NetMsg msg)
        {
            if (sock == null) return;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
                foreach (var r in remotes.Values)
                {
                    if (r.sync == null) continue;
                    try { sock.Send(bytes, bytes.Length, new IPEndPoint(r.sync.PeerIp, r.sync.PeerPort)); }
                    catch { }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Net] broadcast: " + e.Message); }
        }

        // ------------------------------------------------------------------
        // Мастер-сервер
        // ------------------------------------------------------------------
        void RegisterMaster(bool on)
        {
            var p = SaveSystem.Profile;
            string host = p != null && !string.IsNullOrEmpty(p.settings.masterHost) ? p.settings.masterHost : "127.0.0.1";
            int port = p != null ? p.settings.masterPort : 7777;
            var msg = new NetMsg
            {
                t = on ? "reg" : "unreg",
                code = roomCode,
                name = setup != null ? setup.RoomName : "Комната",
                host = ProfileNick(),
                players = PlayerCount,
                max = 8,
                map = setup != null ? setup.MapId : "",
                port = setup != null && setup.Port > 0 ? setup.Port : kHostPort
            };
            try
            {
                using (var c = new UdpClient())
                {
                    var ep = new IPEndPoint(IPAddress.Parse(host), port);
                    var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
                    c.Send(bytes, bytes.Length, ep);
                }
            }
            catch (Exception e) { Debug.LogWarning("[Net] master reg: " + e.Message); }
        }

        void QueryMasterForCode(string code, Action<RoomInfo> cb)
        {
            var p = SaveSystem.Profile;
            string host = p != null && !string.IsNullOrEmpty(p.settings.masterHost) ? p.settings.masterHost : "127.0.0.1";
            int port = p != null ? p.settings.masterPort : 7777;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                RoomInfo found = null;
                try
                {
                    using (var q = new UdpClient())
                    {
                        var ep = new IPEndPoint(IPAddress.Parse(host), port);
                        var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new NetMsg { t = "find", code = code }));
                        q.Send(bytes, bytes.Length, ep);
                        var remote = new IPEndPoint(IPAddress.Any, 0);
                        var ar = q.BeginReceive(null, null);
                        if (ar.AsyncWaitHandle.WaitOne(2500) && ar.IsCompleted)
                        {
                            var r = q.EndReceive(ar, ref remote);
                            var msg = JsonUtility.FromJson<NetMsg>(Encoding.UTF8.GetString(r, 0, r.Length));
                            if (msg != null && msg.t == "found" && msg.pids != null && msg.pids.Length > 0)
                            {
                                found = new RoomInfo
                                {
                                    code = code,
                                    name = msg.nicks != null && msg.nicks.Length > 0 ? msg.nicks[0] : "",
                                    hostNick = msg.hostsArr != null && msg.hostsArr.Length > 0 ? msg.hostsArr[0] : (msg.host ?? ""),
                                    mapId = msg.map ?? "",
                                    hostIp = msg.lookArr != null && msg.lookArr.Length > 0 ? msg.lookArr[0] : remote.Address.ToString(),
                                    port = msg.port > 0 ? msg.port : kHostPort
                                };
                            }
                        }
                    }
                }
                catch (Exception e) { Debug.LogWarning("[Net] master find: " + e.Message); }
                cb(found);
            });
        }

        // ------------------------------------------------------------------
        // Удалённые игроки
        // ------------------------------------------------------------------
        void EnsureLocalSync()
        {
            var g = GrinnerGame.I;
            if (g == null || g.LocalPlayer == null) return;
            var sync = g.LocalPlayer.GetComponent<PlayerNetSync>();
            if (sync == null) sync = g.LocalPlayer.gameObject.AddComponent<PlayerNetSync>();
            sync.BindLocal(g.LocalPlayer.Avatar);
            // хосту нужен адрес клиента для ретрансляции — берём из inbox-эндпоинтов
        }

        Remote GetOrCreateRemote(string pid, string nick, string looks, EndPoint from)
        {
            if (remotes.TryGetValue(pid, out var r) && r.go != null) return r;
            var g = GrinnerGame.I;
            var parent = g != null ? g.PlayerRoot : transform;
            var av = Grinner.Character.GrinnerAvatar.Spawn(nick, false, parent);
            ApplyLooks(av, looks);
            var sync = av.gameObject.AddComponent<PlayerNetSync>();
            sync.BindRemote(av, pid, looks);
            sync.PeerIp = from is IPEndPoint ie ? ie.Address : IPAddress.Loopback;
            sync.PeerPort = from is IPEndPoint ie2 ? ie2.Port : 0;
            r = new Remote { pid = pid, nick = nick, looks = looks, lastSeen = Time.time, go = av.gameObject, sync = sync };
            remotes[pid] = r;
            return r;
        }

        void ApplyLooks(Grinner.Character.GrinnerAvatar av, string looks)
        {
            var parts = (looks ?? "").Split('|');
            var p = new PlayerProfile();
            if (parts.Length > 0) p.bodyColor = parts[0];
            if (parts.Length > 1) p.headColor = parts[1];
            if (parts.Length > 2) p.handColor = parts[2];
            if (parts.Length > 3) p.faceColor = parts[3];
            if (parts.Length > 4) int.TryParse(parts[4], out p.eyeStyle);
            if (parts.Length > 5) int.TryParse(parts[5], out p.grinStyle);
            av.ApplyAppearance(p);
        }

        void RemoveRemote(string pid, bool notify = true)
        {
            if (remotes.TryGetValue(pid, out var r))
            {
                if (r.go != null) Destroy(r.go);
                remotes.Remove(pid);
                if (notify && isHost) BroadcastRoster();
            }
        }

        void BroadcastRoster()
        {
            var pids = new List<string>();
            var nicks = new List<string>();
            var looks = new List<string>();
            foreach (var r in remotes.Values)
            {
                pids.Add(r.pid);
                nicks.Add(r.nick);
                looks.Add(r.looks);
            }
            var msg = new NetMsg
            {
                t = "roster",
                pids = pids.ToArray(),
                nicks = nicks.ToArray(),
                lookArr = looks.ToArray()
            };
            Broadcast(msg);
        }

        // ------------------------------------------------------------------
        // Обработка сообщений (главный поток)
        // ------------------------------------------------------------------
        void Update() { TickInternal(Time.deltaTime); }

        void TickInternal(float deltaTime)
        {
            if (!active)
            {
                // всё равно обрабатываем очередь ответа списка комнат
                if (pendingListDone && pendingListCb != null)
                {
                    var cb = pendingListCb;
                    pendingListCb = null;
                    pendingListDone = false;
                    cb(pendingListResult ?? new List<RoomInfo>());
                }
                return;
            }

            while (inbox.TryDequeue(out var item)) Handle(item.ep, item.json);

            // таймауты
            if (isHost)
            {
                var dead = new List<string>();
                foreach (var r in remotes.Values)
                    if (Time.time - r.lastSeen > kTimeoutHost) dead.Add(r.pid);
                foreach (var d in dead) RemoveRemote(d);

                regT -= deltaTime;
                if (regT <= 0) { regT = 4f; RegisterMaster(true); }
            }
            else
            {
                if (Time.time - lastHostPacket > kTimeoutClient)
                {
                    Toast("Соединение с хостом потеряно");
                    StopInternal();
                    RoomDropped?.Invoke("host");
                    return;
                }
            }

            if (pendingJoinCb != null)
            {
                if (Time.time > joinDeadline)
                {
                    var cb = pendingJoinCb;
                    pendingJoinCb = null;
                    Toast("Не удалось подключиться");
                    cb(false);
                }
            }

            if (pendingListDone && pendingListCb != null)
            {
                var cb = pendingListCb;
                pendingListCb = null;
                pendingListDone = false;
                cb(pendingListResult ?? new List<RoomInfo>());
            }
        }

        void Handle(IPEndPoint ep, string json)
        {
            NetMsg msg;
            try { msg = JsonUtility.FromJson<NetMsg>(json); }
            catch { return; }
            if (msg == null || string.IsNullOrEmpty(msg.t)) return;

            if (isHost) HandleHost(msg, ep);
            else HandleClient(msg, ep);
        }

        void HandleHost(NetMsg msg, IPEndPoint ep)
        {
            switch (msg.t)
            {
                case "join":
                    var pid = "p" + (pidCounter++);
                    var r = GetOrCreateRemote(pid, msg.nick ?? "Игрок", msg.looks, ep);
                    r.lastSeen = Time.time;
                    // приветствие: полный ростер (хост + все подключённые)
                    var wPids = new List<string> { "H" };
                    var wNicks = new List<string> { ProfileNick() };
                    var wLooks = new List<string> { ProfileLooks() };
                    foreach (var other in remotes.Values)
                    {
                        if (other.pid == pid) continue;
                        wPids.Add(other.pid);
                        wNicks.Add(other.nick);
                        wLooks.Add(other.looks);
                    }
                    var welcome = new NetMsg
                    {
                        t = "welcome",
                        pid = pid,
                        map = setup != null ? setup.MapId : "",
                        mode = setup != null ? setup.ModeId : "free",
                        pids = wPids.ToArray(),
                        nicks = wNicks.ToArray(),
                        lookArr = wLooks.ToArray()
                    };
                    SendRaw(welcome, ep);
                    BroadcastRoster();
                    break;

                case "state":
                    if (remotes.TryGetValue(msg.pid ?? "", out var sr))
                    {
                        sr.lastSeen = Time.time;
                        // ретранслируем всем, кроме отправителя
                        var relay = new NetMsg { t = "sstate", from = msg.pid, s = msg.s };
                        var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(relay));
                        foreach (var other in remotes.Values)
                        {
                            if (other.pid == msg.pid || other.sync == null) continue;
                            try { sock.Send(bytes, bytes.Length, new IPEndPoint(other.sync.PeerIp, other.sync.PeerPort)); }
                            catch { }
                        }
                    }
                    break;

                case "emote":
                    var em = new NetMsg { t = "emote", from = msg.pid ?? "", emote = msg.emote };
                    Broadcast(em);
                    break;

                case "leave":
                    RemoveRemote(msg.pid ?? "");
                    break;
            }
        }

        void SendRaw(NetMsg msg, IPEndPoint ep)
        {
            if (sock == null) return;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
                sock.Send(bytes, bytes.Length, ep);
            }
            catch { }
        }

        void HandleClient(NetMsg msg, IPEndPoint ep)
        {
            lastHostPacket = Time.time;
            switch (msg.t)
            {
                case "welcome":
                    myPid = msg.pid ?? "me";
                    // строим удалённых из ростера (хост + другие)
                    if (msg.pids != null)
                    {
                        for (int i = 0; i < msg.pids.Length; i++)
                        {
                            if (msg.pids[i] == myPid) continue;
                            var nick = i < msg.nicks.Length ? msg.nicks[i] : "Игрок";
                            var looks = i < msg.lookArr.Length ? msg.lookArr[i] : "";
                            GetOrCreateRemote(msg.pids[i], nick, looks, ep);
                        }
                    }
                    if (pendingJoinCb != null)
                    {
                        var cb = pendingJoinCb;
                        pendingJoinCb = null;
                        cb(true);
                    }
                    break;

                case "roster":
                    SyncRoster(msg);
                    break;

                case "sstate":
                    if (remotes.TryGetValue(msg.from ?? "", out var r) && r.sync != null && msg.s != null)
                        r.sync.ApplySnapshot(msg.s);
                    break;

                case "emote":
                    if (remotes.TryGetValue(msg.from ?? "", out var re) && re.sync != null)
                        re.sync.PlayEmote(msg.emote);
                    break;

                case "start":
                    RoomStarted?.Invoke(msg.map, msg.mode);
                    break;

                case "bye":
                    Toast("Хост закрыл комнату");
                    StopInternal();
                    RoomDropped?.Invoke("closed");
                    break;
            }
        }

        void SyncRoster(NetMsg msg)
        {
            if (msg.pids == null) return;
            var alive = new HashSet<string>();
            for (int i = 0; i < msg.pids.Length; i++)
            {
                if (msg.pids[i] == myPid) continue;
                alive.Add(msg.pids[i]);
                if (!remotes.ContainsKey(msg.pids[i]))
                {
                    var nick = i < msg.nicks.Length ? msg.nicks[i] : "Игрок";
                    var looks = i < msg.lookArr.Length ? msg.lookArr[i] : "";
                    GetOrCreateRemote(msg.pids[i], nick, looks, null);
                }
            }
            var dead = new List<string>();
            foreach (var k in remotes.Keys) if (!alive.Contains(k)) dead.Add(k);
            foreach (var d in dead) RemoveRemote(d, false);
        }

        // ------------------------------------------------------------------
        void StopInternal()
        {
            if (!active && sock == null) return;
            if (isHost && active)
            {
                var bye = new NetMsg { t = "bye" };
                Broadcast(bye);
                RegisterMaster(false);
            }
            else if (active && sock != null)
            {
                try { SendToHost(new NetMsg { t = "leave", pid = myPid }); } catch { }
            }

            running = false;
            try { sock?.Close(); } catch { }
            sock = null;
            if (recvThread != null) { try { recvThread.Join(200); } catch { } recvThread = null; }
            inbox = new ConcurrentQueue<(IPEndPoint, string)>();

            foreach (var r in remotes.Values) if (r.go != null) Destroy(r.go);
            remotes.Clear();

            active = false;
            isHost = false;
            roomCode = "";
            pendingJoinCb = null;
        }

        static string GenCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var chars = new char[4];
            for (int i = 0; i < 4; i++) chars[i] = alphabet[UnityEngine.Random.Range(0, alphabet.Length)];
            return new string(chars);
        }

        // ------------------------------------------------------------------
        // Отправка состояния локального игрока (вызывается PlayerNetSync)
        // ------------------------------------------------------------------
        public void SendState(float[] s)
        {
            if (!active) return;
            if (isHost)
            {
                var msg = new NetMsg { t = "sstate", from = "H", s = s };
                Broadcast(msg);
            }
            else
            {
                SendToHost(new NetMsg { t = "state", pid = myPid, s = s });
            }
        }
    }
}
