using Workerd = import "../node_modules/workerd/workerd.capnp";
const config :Workerd.Config = (
  services = [(name = "spades", worker = (
    compatibilityDate = "2024-12-01",
    modules = [
      (name = "integration/sockets.js", esModule = embed "sockets.js"),
      (name = "src/online.js", esModule = embed "../src/online.js"),
      (name = "src/matches.js", esModule = embed "../src/matches.js"),
      (name = "src/gameRoom.js", esModule = embed "../src/gameRoom.js"),
      (name = "src/game.js", esModule = embed "../src/game.js"),
      (name = "src/room.js", esModule = embed "../src/room.js")
    ],
    bindings = [
      (name = "QUEUE", durableObjectNamespace = (className = "MatchQueue")),
      (name = "ROOMS", durableObjectNamespace = (className = "GameRoom"))
    ],
    durableObjectNamespaces = [
      (className = "MatchQueue", uniqueKey = "queue", enableSql = true),
      (className = "GameRoom", uniqueKey = "rooms", enableSql = true)
    ],
    durableObjectStorage = (inMemory = void)
  ))]
);
