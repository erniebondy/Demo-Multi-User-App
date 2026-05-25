const http = require("node:http");
const ws = require("ws");
const port = 8184;

const wss = new ws.WebSocketServer({port});

const users = [];

wss.on("error", function (err) {
    console.error("ERROR!", error);
});

wss.on("connection", function (socket, req) {
    console.log(`REQ ${req.method} ${req.url}\n`);

    socket.on("message", function (data, isBinary) {
        const dataObj = JSON.parse(data);
        const {message} = dataObj;
        console.log("MESSAGE:", message);

        if (message === "connect") {
            const {user} = dataObj;
            console.log(user);
            user.Id = users.length + 1;
            users.push(user);

            console.log("SENDING", user.Id);

            // for (const c of wss.clients) {
            //     if (c.readyState === OPEN) {
            //         c.send({message: "new user", userId: user.id});
            //     }
            // }

            socket.send(user.Id);
            sendUpdate("new user", user.Id);
            return;
        }

        if (message === "update") {
            const client = dataObj.user;
            console.log("client", client);

            const idx = users.findIndex(u => u.Id === client.Id);
            users[idx] = client;
            console.log("idx", idx);
            
            console.log("SENDING", users);
            sendUpdate("update", users);
            return;
        }
    });
    
    function sendUpdate(message, data) {
        
        for (const c of wss.clients) {
            if (c.readyState === ws.OPEN) {
                c.send(JSON.stringify({message, data}));
            }
        }
    }

    
});



// const server = http.createServer();

// server.on("upgrade", (req, socket, head) => {
//     console.log("~UPGRADE~");
// });

// server.on("request", (req, rsp) => {
//     console.log(`REQ ${req.method} ${req.url}`);
//     rsp.end("ok");
// });

// server.listen(port, () => {
//     console.log(`Listening to ${port}`);
// });