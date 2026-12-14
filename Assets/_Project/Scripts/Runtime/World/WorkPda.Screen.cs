using System.Linq;
using Beacon.Player;
using UnityEngine;

namespace Beacon.World
{
    public sealed partial class WorkPda
    {
        const int W = 160, H = 192, Row = 20, FirstRow = 43, Visible = 6;
        static readonly Color32 Paper = new(173,191,141,255), Ink = new(38,54,40,255);
        static readonly Color32 Card = new(201,211,170,255), Amber = new(226,182,98,255);
        readonly PhoneCanvas canvas = new(W,H);
        Texture2D texture;
        Material glass;
        Vector2 cursor;
        float nextDraw;
        int scroll, selectedTicket;
        bool details;
        WorkOrder[] orders = System.Array.Empty<WorkOrder>();

        void InitScreen()
        {
            texture = new Texture2D(W,H,TextureFormat.RGBA32,false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            glass = lcd.material;
            glass.SetTexture("_BaseMap", texture);
        }

        void OnDestroy() { Destroy(texture); Destroy(glass); Destroy(beep); }

        void Navigate()
        {
            if (State.battery <= 0) return;
            var delta = input.PointerDelta;
            cursor.x = Mathf.Clamp(cursor.x + delta.x * .09f, 1, W-2);
            cursor.y = Mathf.Clamp(cursor.y - delta.y * .09f, 1, H-2);
            if (input.SecondaryPressed) details = false;
            if (details)
            {
                if (input.PrimaryPressed && cursor.y >= 170) details = false;
            }
            else if (input.PrimaryPressed && cursor.y >= FirstRow && cursor.y < FirstRow + Visible * Row)
            {
                int index = scroll + (int)(cursor.y-FirstRow)/Row;
                if (index <= orders.Length)
                {
                    selectedTicket = index == 0 ? -1 : orders[index-1].ticket;
                    details = true;
                }
            }
            if (!details && input.Zoom != 0) scroll -= (int)Mathf.Sign(input.Zoom);
        }

        void DrawScreen()
        {
            nextDraw = Time.unscaledTime + .4f;
            canvas.Clear(State.battery > 0 ? Paper : Ink);
            if (State.battery > 0)
            {
                orders = dispatcher.Open.Where(o => o.issued <= State.bulletinDay).ToArray();
                scroll = Mathf.Clamp(scroll,0,Mathf.Max(0,orders.Length+1-Visible));
                canvas.Rect(0,0,W,16,Ink);
                canvas.Text(4,4,"SONES / DISTRICT 7",Paper);
                canvas.TextRight(W-4,4,$"{Percent}%",Paper);
                if (!State.carried)
                {
                    canvas.Text(8,38,"CHARGING CRADLE",Ink);
                    canvas.Rect(8,55,144,14,Ink);
                    canvas.Rect(10,57,140,10,Paper);
                    canvas.Rect(10,57,Mathf.RoundToInt(140*State.battery),10,Ink);
                    canvas.Text(8,88, State.unread ? "NEW FIELD BULLETIN" : "RECEIVER READY",Ink);
                }
                else if (details) DrawDetail();
                else
                {
                    canvas.Text(4,25,"FIELD INBOX",Ink);
                    canvas.TextRight(W-4,25,$"ORDERS: {orders.Length}",Ink);
                    for (int row=0; row<Visible && row+scroll<=orders.Length; row++)
                    {
                        int index = row+scroll, y = FirstRow+row*Row;
                        string title = index == 0 ? "DISTRICT BULLETIN" : $"{orders[index-1].site}   #{orders[index-1].ticket}";
                        bool over = cursor.y >= y && cursor.y < y+Row;
                        canvas.Rect(2,y,W-4,Row-2,over ? Ink : index == 0 ? Amber : Card);
                        canvas.Text(6,y+5,index == 0 ? "i" : ">",over ? Amber : Ink);
                        canvas.Text(18,y+5,title,over ? Paper : Ink);
                    }
                    canvas.Rect(0,169,W,23,Ink);
                    canvas.Text(4,176,"TAP: OPEN   WHEEL: LIST",Paper);
                }
                if (raised) canvas.Ring((int)cursor.x,(int)cursor.y,3,Ink);
            }
            texture.SetPixels32(canvas.Pixels);
            texture.Apply(false);
        }

        void DrawDetail()
        {
            var order = orders.FirstOrDefault(o => o.ticket == selectedTicket);
            string title = selectedTicket < 0 ? "DISTRICT BULLETIN" : $"WORK ORDER {selectedTicket}";
            string message = selectedTicket < 0 ? dispatcher.Bulletin(State.bulletinDay) :
                order.site == null ? "Order closed." : $"Site {order.site}. Lamp fault. {Dispatcher.Due(order.due,cycle.Day)}.";
            if (string.IsNullOrEmpty(message)) message = "No additional instructions.";
            canvas.Rect(2,20,W-4,19,selectedTicket < 0 ? Amber : Card);
            canvas.Text(6,26,title,Ink);
            string line = "";
            int y = 47;
            foreach (string word in message.ToUpperInvariant().Split(' '))
            {
                if (line.Length + word.Length + 1 > 25) { canvas.Text(4,y,line,Ink); y+=12; line=""; }
                line = line.Length == 0 ? word : line+" "+word;
            }
            canvas.Text(4,y,line,Ink);
            canvas.Rect(0,169,W,23,Ink);
            canvas.Text(6,176,"< BACK TO INBOX",Paper);
        }
    }
}
