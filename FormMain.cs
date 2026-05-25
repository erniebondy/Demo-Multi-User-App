using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace Demo_Multi_User {  

    public partial class FormMain : Form {

        const string API_URL = "ws://localhost:8184/";
        Uri API_URI = new Uri(API_URL);
        Label cursor;
        //List<User> users;
        User me;
        ClientWebSocket client;
        CancellationToken cancellation;

        public FormMain() {
            InitializeComponent();

            cancellation = CancellationToken.None;
            //users = new List<User>();
            cursor = new Label();
            cursor.Width = 32;
            cursor.Height = 32;
            cursor.BackColor = Color.White;
            cursor.Enabled = false;
            this.Controls.Add(cursor);
            me = new User(new Point(cursor.Left, cursor.Top), cursor.BackColor.ToArgb());
        }

        private void FormMain_MouseMove(object sender, MouseEventArgs e) {
            cursor.Left = (int)(e.X - (cursor.Width * 0.5));
            cursor.Top = (int)(e.Y - (cursor.Height * 0.5));
            me.Position = cursor.Location;

            if (me.Id < 1) {
                return;
            }

            // Send server updated position
            object msg = new { message = "update", user = me };
            string json = JsonSerializer.Serialize(msg);
            ArraySegment<byte> buffer = new ArraySegment<byte>(Encoding.UTF8.GetBytes(json));
            client.SendAsync(buffer, WebSocketMessageType.Text, true, cancellation);
        }

        private void btnColorPicker_Click(object sender, EventArgs e) {
            dlgColor.ShowDialog();
            cursor.BackColor = dlgColor.Color;
            me.Argb = cursor.BackColor.ToArgb();
        }
        
        private void FormMain_FormClosing(object sender, FormClosingEventArgs e) {
            client?.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None);
        }

        private async void btnConnect_Click(object sender, EventArgs e) {

            if (txtUsername.Text.Trim().Length < 1) {
                return;
            }

            string username = txtUsername.Text.Trim();
            me.Name = username;    

            client = new ClientWebSocket();
            await client.ConnectAsync(API_URI, cancellation);

            object msg = new { message = "connect", user = me };
            string json = JsonSerializer.Serialize(msg);

            ArraySegment<byte> buffer = new ArraySegment<byte>(Encoding.UTF8.GetBytes(json));
            await client.SendAsync(buffer, WebSocketMessageType.Text, true, cancellation);

            buffer = new ArraySegment<byte>(new byte[2048]);

            StringBuilder sb = new StringBuilder();

            WebSocketReceiveResult result;
            do {
                result = await client.ReceiveAsync(buffer, cancellation);
                sb.Append(Encoding.UTF8.GetChars(buffer.Array, 0, result.Count));
            } while (!result.EndOfMessage);

            string data = sb.ToString();
            me.Id = long.Parse(data);
            Console.WriteLine($"Connected user {me.Name} with ID {me.Id}");

            btnConnect.Enabled = false;

            ReceiveLoop();
        }

        async void ReceiveLoop() {

            ArraySegment<byte> buffer = buffer = new ArraySegment<byte>(new byte[2048]);
            StringBuilder sb = new StringBuilder();
            while (client.State == WebSocketState.Open && !cancellation.IsCancellationRequested) {

                WebSocketReceiveResult result;
                bool endOfMessage = false;
                do {
                    try {
                        result = await client.ReceiveAsync(buffer, cancellation);
                        sb.Append(Encoding.UTF8.GetChars(buffer.Array, 0, result.Count));
                        endOfMessage = result.EndOfMessage;
                    } catch {
                        continue;
                    }
                } while (!endOfMessage);

                if (sb.Length < 1) {
                    //sb.Clear();
                    //Array.Clear(buffer.Array, 0, buffer.Array.Length);
                    continue;
                }

                Console.WriteLine("DATA RECEIVED!");
                string data = sb.ToString();

                Console.WriteLine(data);
                Console.WriteLine();

                JsonElement jsObj = JsonSerializer.Deserialize<JsonElement>(data);
                string message = jsObj.GetProperty("message").Deserialize<string>();

                switch (message) {
                    case "new user":
                        long userId = jsObj.GetProperty("data").Deserialize<long>();
                        AddNewUser(userId);
                        break;
                    case "update":
                        User[] users = jsObj.GetProperty("data").Deserialize<User[]>();
                        UpdateUsers(users);
                        break;
                    default:
                        break;
                }

                sb.Clear();
                Array.Clear(buffer.Array, 0, buffer.Array.Length);

                //User[] users = JsonSerializer.Deserialize<User[]>(data);
                //var others = users.Where(u => u.Id != me.Id);
                //foreach (User u in others) {
                //    Console.WriteLine($"Other user: {u.Id}: {u.Name} - X: {u.Position.X} Y: {u.Position.Y}");
                //}
            }

        }

        void AddNewUser(long userId) {
            Label l = new Label();
            l.Name = "user_" + userId;
            //l.BackColor
            this.Controls.Add(l);
        }

        void UpdateUsers(User[] users) {

            // Update user positions
            foreach (User user in users) {
                if (user.Id == me.Id) {
                    continue;
                }

                Label l = (Label)this.Controls["user_" + user.Id];
                if (l == null) {
                    AddNewUser(user.Id);
                    l = (Label)this.Controls["user_" + user.Id];
                }

                l.Location = user.Position;
                l.BackColor = user.GetColor();

            }

        }
    }

    class User {
        public long Id { get; set; }
        public Point Position { get; set; }
        public int Argb { get; set; }
        public string Name { get; set; }    

        public User() { }
        public User(Point position, int argb) {
            this.Argb = argb;
            this.Id = -1;
            this.Position = position;
        }

        public Color GetColor() {
            return Color.FromArgb(this.Argb);
        }

    }
}
