using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>What FYR/OS and FIELD TERMINAL 2.1 put on the screen, and what the keys do on each screen.</summary>
    public sealed partial class HutComputer
    {
        enum Mode { Login, Password, Menu, Page, Mail, Shell }

        /// <summary>What the last dial-up brought: the terminal shows this, not the live world.</summary>
        sealed class Contact
        {
            public int Day;
            public float Hour;
            public WorkOrder[] Orders;
            public (string id, TowerState state)[] Board;
        }

        const int MessagePage = 100;
        static readonly string Rule = new('-', Columns);
        static readonly string[] Back = { "", Rule, "0 BACK" };

        static readonly string[] Lighthouse = new[]
        {
            "", "", ".", "\\  |  /", "--  (#)  --", "/ [=] \\", "|#|", "|=|", "|#|", "/|=|\\", "/ |#| \\", "/__|=|__\\",
            new string('-', 35), "", "F Y R / O S", "", "4.2", "", "(C) 1971-1997 FYRDATA AB, SUNDSVALL",
        }.Select(Center).ToArray();

        static readonly string[] Help =
        {
            "LIST            FILES IN YOUR AREA",
            "SHOW <FILE>     SHOW A FILE ON THE SCREEN",
            "PRINT <FILE>    PRINT A FILE ON LPT1",
            "DIAL            CONNECT TO THE GATEWAY",
            "LOG             THE SYSTEM LOG SINCE START-UP",
            "RECOVER <FILE>  RESTORE A DELETED FILE",
            "MENU            BACK TO FIELD TERMINAL",
            "LOGOFF          END THE SESSION",
        };

        const string Readme =
            "Halcrest Infrastructure field terminal, District 7. This terminal is for dispatch data only. Do not install " +
            "software and do not change the modem settings. The terminal shares the hut's phone line: while it is " +
            "connected, dispatch cannot reach you. IT support, weekdays 09-15: 063-15 54 10.";

        /// <summary>Halcrest's automated mail, by the day it is sent. Life from home comes by phone, not here.</summary>
        static readonly (int day, string from, string subject, string body)[] Mails =
        {
            (0, "HALCREST HR", "WELCOME TO DISTRICT 7",
                "Welcome to Halcrest Infrastructure. Your field account is FIELD. Dispatch calls the hut every morning " +
                "at 07:30 with your work orders. Order sheets, the alarm board, the forecast and this mailbox are " +
                "updated when the terminal connects to the gateway. The terminal shares the hut's phone line: while it " +
                "is connected, calls cannot reach you. Please keep connections short."),
            (2, "HSE", "MANDATORY: WORKING AT HEIGHT 2",
                "All field staff must complete the course Working at Height, part 2, before 30 November. Start the " +
                "course video from your terminal. [ATTACHMENT HEIGHT2.MPG: FORMAT NOT SUPPORTED BY FIELD TERMINAL 2.1]"),
            (4, "TIMESHEETS", "TIMESHEET WEEK 45 MISSING",
                "Your timesheet for week 45 has not been received. Timesheets are submitted from the field terminal " +
                "before Friday 12:00. This is an automated message. Do not reply."),
            (7, "ASSET MANAGEMENT", "DEMOLITION SCHEDULE 2020",
                "Coverage in District 7 moves to the new network in 2020. The masts will be taken down in this order. " +
                "Spring: T-05, T-08, T-10. Summer: T-02, T-06, T-09. Autumn: the remaining sites. Do not order spare " +
                "parts for these sites beyond your current stock."),
            (9, "HALCREST HR", "OPEN ITEMS: PERSSON, PER",
                "Employee: Persson, Per. Field technician, District 7. Assignment ended early, February 2019. " +
                "Equipment not returned: mobile phone (Ericsson), district map. Final settlement is on hold until the " +
                "items are returned. If they are found at the hut, send them to the regional office in Östersund."),
            (11, "TIMESHEETS", "TIMESHEET WEEK 46 MISSING",
                "Your timesheet for week 46 has not been received. Timesheets are submitted from the field terminal " +
                "before Friday 12:00. This is an automated message. Do not reply."),
        };

        Mode mode;
        string user;
        Contact contact;
        int page, shownMinute;
        readonly List<string> journal = new();

        int Minute => cycle.Day * 24 * 60 + Mathf.FloorToInt(cycle.Hour * 60f);
        string Now => Stamp(cycle.Day, cycle.Hour);
        IEnumerable<(int day, string from, string subject, string body)> Inbox =>
            Mails.Where(m => contact != null && m.day <= contact.Day);

        static string Date(int day) => DayNightCycle.FormatDate(DayNightCycle.FirstDay.AddDays(day));
        static string Stamp(int day, float hour) => $"{Date(day)} {DayNightCycle.Format(hour)}";
        static string Center(string text) => new string(' ', Mathf.Max(0, (Columns - text.Length) / 2)) + text;
        static string Spread(string left, string right) => left + right.PadLeft(Columns - left.Length);
        void Journal(string what) => journal.Add($"{Now}  {what}");

        void Boot()
        {
            PowerOn();
            lines.Clear();
            journal.Clear();
            contact = null;
            user = null;
            Journal("POWER ON");
            Then(0.6f, () =>
            {
                speaker.PlayOneShot(beep);
                Print("FYRDATA FD 520   BIOS 2.06   (C) 1998 FYRDATA AB, SUNDSVALL");
                Print("");
            });
            Then(1.5f, () => Print("MEMORY TEST ...... 16384K OK"));
            Then(1.5f, () => Print("DISK 0 ........... 1210 MB"));
            Then(0.8f, () => Print("MODEM COM2 ....... 14400 BPS"));
            Then(0.8f, () => Print("PRINTER LPT1 ..... READY"));
            Then(1.2f, () =>
            {
                speaker.PlayOneShot(seek);
                Print("");
                Print("LOADING FYR/OS 4.2");
            });
            Then(2.5f, () =>
            {
                speaker.PlayOneShot(seek);
                Print("CHECKING DISK 0 ...");
            });
            Then(3.5f, () =>
            {
                speaker.PlayOneShot(seek);
                Print("  2291 FILES  0 ERRORS");
            });
            Then(1.5f, () => Show(Lighthouse));
            Then(4.5f, LogIn);
        }

        void LogIn()
        {
            Show(new[]
            {
                "PROPERTY OF HALCREST INFRASTRUCTURE. UNAUTHORIZED ACCESS PROHIBITED.",
                Rule,
                Spread("HALCREST FIELD TERMINAL 2.1", "DISTRICT 7  RÖDÅDALEN"),
                Spread("FYR/OS 4.2", "TERACOM ASSET 04-11873"),
                "",
            });
            Ask(Mode.Login, "LOGIN: ");
        }

        /// <summary>A printable key. Menus act on digits at once; the login, password and command line collect text.</summary>
        void Type(char c)
        {
            switch (mode)
            {
                case Mode.Menu:
                    Pick(c);
                    break;
                case Mode.Page when c == '0':
                    GoBack();
                    break;
                case Mode.Page when c == '1' && page == 1:
                    PrintSheet(() => Ask(Mode.Page, "SELECT: "));
                    break;
                case Mode.Mail when c == '0':
                    ShowMenu();
                    break;
                case Mode.Mail when c is >= '1' and <= '9' && c - '1' < Inbox.Count():
                    var mail = Inbox.ElementAt(c - '1');
                    page = MessagePage;
                    Show(new[] { $"FROM:     {mail.from}", $"DATE:     {Date(mail.day)} 2019", $"SUBJECT:  {mail.subject}", Rule }
                        .Concat(Wrap(mail.body.ToUpperInvariant(), Columns - 2)).Concat(Back));
                    Ask(Mode.Page, "SELECT: ");
                    break;
                case Mode.Login or Mode.Password or Mode.Shell:
                    Append(c);
                    break;
            }
        }

        void Enter()
        {
            string text = entry.ToString().Trim();
            if (mode is Mode.Login or Mode.Password or Mode.Shell)
                Print(prompt + (masked ? new string('*', entry.Length) : entry.ToString()));
            entry.Clear();
            switch (mode)
            {
                case Mode.Login when text == "FIELD":
                    user = text;
                    Journal("LOGIN FIELD");
                    Then(1f, ShowMenu);
                    break;
                case Mode.Login when text == "PERSSON":
                    Ask(Mode.Password, "PASSWORD: ", hide: true);
                    break;
                case Mode.Login:
                    Then(text.Length > 0 ? 1f : 0f, () =>
                    {
                        if (text.Length > 0) Print($"UNKNOWN USER {text}.");
                        Ask(Mode.Login, "LOGIN: ");
                    });
                    break;
                case Mode.Password:
                    Then(2f, () =>
                    {
                        Journal("LOGIN PERSSON REFUSED");
                        Print("ACCESS DENIED. ACCOUNT LOCKED BY ADMINISTRATOR.");
                        Print("");
                        Ask(Mode.Login, "LOGIN: ");
                    });
                    break;
                case Mode.Shell:
                    Command(text);
                    break;
                case Mode.Page:
                    GoBack();
                    break;
                case Mode.Mail:
                    ShowMenu();
                    break;
            }
        }

        void ShowMenu()
        {
            shownMinute = Minute;
            Show(new[]
            {
                Spread("HALCREST FIELD TERMINAL 2.1", "DISTRICT 7  RÖDÅDALEN"),
                Spread($"USER {user}", Now),
                Rule,
                "",
                "   1   WORK ORDERS" + (contact == null ? "" : $" ({contact.Orders.Length})"),
                "   2   ALARM BOARD",
                "   3   SMHI FORECAST",
                "   4   MAIL" + (contact == null ? "" : $" ({Inbox.Count()})"),
                "   5   CONNECT TO GATEWAY",
                "",
                "   9   COMMAND LINE",
                "   0   LOG OFF",
                "",
                contact == null ? "   NO CONTACT WITH THE GATEWAY SINCE START-UP." : $"   LAST CONTACT {Stamp(contact.Day, contact.Hour)}",
                "",
            });
            Ask(Mode.Menu, "SELECT: ");
        }

        void Pick(char c)
        {
            switch (c)
            {
                case '1':
                    ShowPage(1, OrderLines().Concat(new[] { "", Rule, "1 PRINT ORDER SHEET     0 BACK" }));
                    break;
                case '2':
                    ShowPage(2, BoardLines().Concat(Back));
                    break;
                case '3':
                    ShowPage(3, ForecastLines().Concat(Back));
                    break;
                case '4':
                    page = 4;
                    Show(new[] { Spread("MAIL  FIELD, DISTRICT 7", $"{Inbox.Count()} MESSAGES"), Rule }
                        .Concat(contact == null ? new[] { "NO MAIL. CONNECT TO THE GATEWAY (MENU 5)." } : Inbox.Select((m, i) =>
                            $" {i + 1}  {Date(m.day),-11}{m.from,-18}{m.subject}"))
                        .Concat(new[] { "", Rule, "1-9 READ     0 BACK" }));
                    Ask(Mode.Mail, "SELECT: ");
                    break;
                case '5':
                    page = 5;
                    Show(new[] { "CONNECT TO GATEWAY", Rule });
                    Dial(() =>
                    {
                        Print("");
                        Print("0 BACK");
                        Ask(Mode.Page, "SELECT: ");
                    });
                    break;
                case '9':
                    Show(new[] { "FYR/OS 4.2  (C) 1971-1997 FYRDATA AB", "TYPE HELP FOR THE COMMANDS, MENU TO GO BACK.", "" });
                    Ask(Mode.Shell, "FYR> ");
                    break;
                case '0':
                    Journal("LOGOFF FIELD");
                    LogIn();
                    break;
            }
        }

        void ShowPage(int id, IEnumerable<string> text)
        {
            page = id;
            Show(text);
            Ask(Mode.Page, "SELECT: ");
        }

        void GoBack()
        {
            if (page != MessagePage) ShowMenu();
            else Pick('4');
        }

        void Command(string line)
        {
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string verb = words.Length > 0 ? words[0] : "", file = words.Length > 1 ? words[1] : "";
            switch (verb)
            {
                case "":
                    break;
                case "HELP":
                    Help.ToList().ForEach(Print);
                    break;
                case "LIST":
                    Print($"ORDERS.TXT    2 KB   {(contact == null ? "EMPTY" : Stamp(contact.Day, contact.Hour))}");
                    Print("SITES.TXT     4 KB   12 MAR 2017");
                    Print("README.TXT    1 KB   2 JAN 2017");
                    break;
                case "SHOW" when File(file) is { } text:
                    text.ToList().ForEach(Print);
                    break;
                case "PRINT" when file == "ORDERS.TXT":
                    PrintSheet(ShellPrompt);
                    return;
                case "PRINT" when File(file) != null:
                    speaker.PlayOneShot(printer);
                    Then(printer.length, () => Print($"{file} PRINTED ON LPT1."));
                    Then(0.2f, ShellPrompt);
                    return;
                case "SHOW" or "PRINT" or "RECOVER" when file.Length == 0:
                    Print($"{verb} WHICH FILE?");
                    break;
                case "SHOW" or "PRINT":
                    Print($"FILE NOT FOUND: {file}");
                    break;
                case "RECOVER":
                    Print("RECOVER: NOT PERMITTED FOR USER FIELD.");
                    break;
                case "DIAL":
                    Dial(ShellPrompt);
                    return;
                case "LOG":
                    journal.ForEach(Print);
                    break;
                case "MENU" or "EXIT":
                    ShowMenu();
                    return;
                case "LOGOFF" or "LOGOUT" or "BYE":
                    Journal("LOGOFF FIELD");
                    LogIn();
                    return;
                default:
                    Print($"UNKNOWN COMMAND {verb}. TYPE HELP.");
                    break;
            }
            ShellPrompt();

            void ShellPrompt() => Ask(Mode.Shell, "FYR> ");
        }

        string[] File(string name) => name switch
        {
            "ORDERS.TXT" => OrderLines().ToArray(),
            "SITES.TXT" => SiteLines().ToArray(),
            "README.TXT" => Wrap(Readme.ToUpperInvariant(), Columns - 2).ToArray(),
            _ => null,
        };

        /// <summary>The modem screech, then the gateway's data. The phone line is busy from dialing to hanging up.</summary>
        void Dial(Action after)
        {
            if (dispatcher.Ringing)
            {
                Print("LINE IN USE. TRY AGAIN WHEN THE PHONE IS QUIET.");
                after();
                return;
            }
            dispatcher.LineBusy = true;
            Journal("DIAL GATEWAY");
            speaker.PlayOneShot(modem);
            Then(0.5f, () => Print("ATDT 063-15 54 00"));
            Then(9f, () => Print("CONNECT 14400/ARQ/V42BIS"));
            Then(1.5f, () => Print("HALCREST GATEWAY D7. USER FIELD."));
            Then(3f, () => Print($"RECEIVING WORK ORDERS ......... {dispatcher.Open.Count()}"));
            Then(4f, () => Print($"RECEIVING ALARM BOARD ......... {Tower.All.Count(t => t.Listed)} SITES"));
            Then(3.5f, () => Print("RECEIVING SMHI FORECAST ....... OK"));
            Then(3.5f, () => Print($"RECEIVING MAIL ................ {Mails.Count(m => m.day <= cycle.Day)} MESSAGES"));
            Then(3f, () =>
            {
                contact = new Contact
                {
                    Day = cycle.Day,
                    Hour = cycle.Hour,
                    Orders = dispatcher.Open.ToArray(),
                    Board = Tower.All.Where(t => t.Listed).OrderBy(t => t.Id, StringComparer.Ordinal).Select(t => (t.Id, t.State)).ToArray(),
                };
                dispatcher.LineBusy = false;
                Journal("HANG UP");
                Print("NO CARRIER");
            });
            Then(0.5f, after);
        }

        void PrintSheet(Action after)
        {
            if (contact == null || contact.Orders.Length == 0)
            {
                Print(contact == null ? "NO ORDERS RECEIVED YET. CONNECT FIRST." : "NO OPEN ORDERS TO PRINT.");
                after();
                return;
            }
            var tickets = contact.Orders.Select(o => o.ticket).ToArray();
            speaker.PlayOneShot(printer);
            Then(0.2f, () => Print("PRINTING ORDER SHEET ON LPT1 ..."));
            Then(printer.length, () =>
            {
                dispatcher.MarkPrinted(tickets);
                Journal("PRINT ORDER SHEET");
                Print("DONE.");
            });
            Then(0.2f, after);
        }

        IEnumerable<string> OrderLines()
        {
            yield return Spread("WORK ORDERS  DISTRICT 7", contact == null ? "" : $"AS OF {Stamp(contact.Day, contact.Hour)}");
            yield return Rule;
            if (contact == null) yield return "NO DATA. CONNECT TO THE GATEWAY (MENU 5).";
            else if (contact.Orders.Length == 0) yield return "NO OPEN WORK ORDERS.";
            else
            {
                yield return "TICKET  SITE  GRID  FAULT       DUE         ACCESS";
                foreach (var o in contact.Orders)
                {
                    string due = o.due < cycle.Day ? "OVERDUE" : o.due == cycle.Day ? "TODAY" : Date(o.due);
                    yield return $"{o.ticket,-8}{o.site,-6}{Grid(o.site),-6}{"L1 LAMP OUT",-12}{due,-12}{Access(o.site)}";
                }
            }
        }

        IEnumerable<string> BoardLines()
        {
            yield return Spread("ALARM BOARD  DISTRICT 7", contact == null ? "" : $"AS OF {Stamp(contact.Day, contact.Hour)}");
            yield return Rule;
            if (contact == null)
            {
                yield return "NO DATA. CONNECT TO THE GATEWAY (MENU 5).";
                yield break;
            }
            for (int i = 0; i < contact.Board.Length; i += 4)
                yield return string.Concat(contact.Board.Skip(i).Take(4).Select(s => $"{s.id,-6}{(s.state == TowerState.Failed ? "LAMP FAULT" : "OK"),-14}"));
            yield return "";
            yield return $"{contact.Board.Count(s => s.state == TowerState.Failed)} SITES IN ALARM. A REPAIRED SITE CLEARS AT THE NEXT CONTACT.";
        }

        static readonly string[] Winds = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        static readonly string[] Skies = { "CLEAR", "PARTLY CLOUDY", "OVERCAST", "LOW CLOUD, FOG", "FOG IN THE VALLEYS" };

        // shortcut: the forecast is flavour, the game has no weather yet; drive it from the weather once there is one.
        IEnumerable<string> ForecastLines()
        {
            yield return Spread("SMHI FORECAST  JÄMTLAND MOUNTAINS", contact == null ? "" : $"ISSUED {Date(contact.Day)} 06:00");
            yield return Rule;
            if (contact == null)
            {
                yield return "NO DATA. CONNECT TO THE GATEWAY (MENU 5).";
                yield break;
            }
            yield return "              TEMP     WIND           SKY";
            string warning = "NO WARNINGS IN FORCE.";
            for (int day = contact.Day; day < contact.Day + 3; day++)
            {
                int temperature = Mathf.RoundToInt(-1f - day * 0.25f + Dispatcher.Roll(day, 101) * 8f - 4f);
                int wind = 2 + (int)(Dispatcher.Roll(day, 102) * 15f);
                string sky = Skies[(int)(Dispatcher.Roll(day, 103) * Skies.Length)], from = Winds[(int)(Dispatcher.Roll(day, 104) * Winds.Length)];
                string name = day == contact.Day ? "TODAY" : Date(day);
                yield return $"{name,-14}{temperature + " C",-9}{from + " " + wind + " M/S",-15}{sky}";
                if (wind >= 14 && warning.StartsWith("NO")) warning = $"CLASS 1 WARNING: STRONG WIND IN THE MOUNTAINS, {name}.";
            }
            yield return "";
            yield return warning;
        }

        static IEnumerable<string> SiteLines()
        {
            yield return "SITE  GRID  DECK   ACCESS";
            foreach (var tower in Tower.All.Where(t => t.Listed).OrderBy(t => t.Id, StringComparer.Ordinal))
                yield return $"{tower.Id,-6}{Grid(tower.Id),-6}{Mathf.RoundToInt(tower.DeckY - tower.transform.position.y) + " M",-7}{Access(tower.Id)}";
        }

        static string Grid(string site)
        {
            if (Tower.Find(site) is not { } tower) return "?";
            var p = tower.transform.position;
            return Valley.GridRef(p.x, p.z);
        }

        /// <summary>The nearest road to a site and how far it is on foot from there, as the crow flies.</summary>
        static string Access(string site)
        {
            if (Tower.Find(site) is not { } tower) return "";
            var at = new Vector2(tower.transform.position.x, tower.transform.position.z);
            var road = Valley.Roads.OrderBy(r => r.DistanceTo(at)).First();
            int metres = Mathf.RoundToInt(road.DistanceTo(at) / 10f) * 10;
            string name = road.Kind switch { RoadKind.Main => "MAIN ROAD", RoadKind.Village => "VILLAGE ROAD", _ => "FOREST TRACK" };
            return metres < 30 ? $"BY THE {name}" : $"{name}, {metres} M ON FOOT";
        }

        static IEnumerable<string> Wrap(string text, int width)
        {
            var line = new StringBuilder();
            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > width)
                {
                    yield return line.ToString();
                    line.Clear();
                }
                if (line.Length > 0) line.Append(' ');
                line.Append(word);
            }
            if (line.Length > 0) yield return line.ToString();
        }
    }
}
