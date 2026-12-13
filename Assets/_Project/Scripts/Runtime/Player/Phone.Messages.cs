using System;
using System.Collections.Generic;
using System.Linq;
using Beacon.World;

namespace Beacon.Player
{
    /// <summary>One text, sent at a fixed game time; it arrives with the first signal after that.</summary>
    public readonly struct Message
    {
        public readonly int Day;
        public readonly float Hour;
        public readonly string Thread, Text;
        /// <summary>+1: sent only if Mamma has had a heart back; -1: only if she has not; 0: always.</summary>
        public readonly int Heart;

        public Message(int day, float hour, string thread, string text, int heart = 0, string key = null)
        {
            Day = day;
            Hour = hour;
            Thread = thread;
            Text = text;
            Heart = heart;
            Key = key ?? FormattableString.Invariant($"{day}/{hour:0.00}{(heart > 0 ? "+" : heart < 0 ? "-" : "")}/{thread}");
        }

        /// <summary>Stable name for the save: day, hour and thread.</summary>
        public string Key { get; }
        public float Time => Day * 24f + Hour;
    }

    public sealed partial class Phone
    {
        public const string Mamma = "Mamma", Elin = "Elin", Group = "E16 Chalmers", Telia = "Telia", PostNord = "PostNord", Smhi = "SMHI";
        const string WelcomeKey = "norway";

        /// <summary>The people Oskar can send a heart to. He never writes back in words.</summary>
        public static bool Personal(string thread) => thread is Mamma or Elin or Group;

        /// <summary>Everything anyone sends this winter, in the order it is sent. Day 0 is Monday 4 November 2019.</summary>
        public static readonly IReadOnlyList<Message> Messages = Script().Concat(Warnings()).OrderBy(m => m.Time).ToList();

        static Message Welcome(float time) => new((int)(time / 24f), time % 24f, Telia,
            "Welcome to Norway! You can call, text and surf as at home in the EU/EEA. /Telia", key: WelcomeKey);

        /// <summary>SMHI pushes a class 1 warning the evening before a windy day, from the forecast the computer shows.</summary>
        static IEnumerable<Message> Warnings()
        {
            for (int day = 0; day < 47; day++)
            {
                var tomorrow = Forecast.For(day + 1);
                if (tomorrow.wind < Forecast.StrongWind) continue;
                string date = DayNightCycle.FormatDate(DayNightCycle.FirstDay.AddDays(day + 1));
                yield return new Message(day, 18f, Smhi,
                    $"Class 1 warning: strong wind in the Jämtland mountains on {date}, up to {tomorrow.wind} m/s. Avoid exposed places.");
            }
        }

        static IEnumerable<Message> Script() => new[]
        {
            // Before and during the trip north: all of it arrives with the first signal on T-01's deck.
            new Message(-1, 20.5f, Mamma, "Did you pack Mormor's wool socks? The thick ones, not the thin ones."),
            new Message(-1, 22.4f, Group, "Johan: who's in for the Lucia sittning? Need numbers by Friday"),
            new Message(0, 6.3f, Mamma, "Have a good trip, gubben. Text me when you're there."),
            new Message(0, 9.1f, Elin, "did u take my charger. the white one. OSKAR"),
            new Message(0, 11f, PostNord, "Your parcel 00370 4417 5521 can be collected at ICA Nära Majorna, Göteborg, until 18 Nov."),
            new Message(0, 13.4f, Mamma, "Are you on the train? Is it on time?"),
            new Message(0, 15.8f, Group, "Sara: I GOT IT!!! Ericsson, Kista, I start in January"),
            new Message(0, 15.82f, Group, "Johan: grattis!!"),
            new Message(0, 15.84f, Group, "Ali: insane. Oskar, where are you these days?"),
            new Message(0, 18.9f, Mamma, "Oskar? Just say you arrived."),
            new Message(0, 20.2f, Telia, "Missed calls: Mamma (2), last at 20:05. Call 2222 for voicemail."),
            new Message(0, 21.6f, Elin, "mamma is freaking out btw. text her"),

            // The first week.
            new Message(1, 7.1f, Mamma, "Pappa says there's no coverage in those valleys. Eat breakfast, it's a long day."),
            new Message(1, 12.3f, Group, "Johan: julbord on 13 Dec at Feskekörka? 450 kr"),
            new Message(1, 18.6f, Elin, "is it true there are wolves"),
            new Message(1, 20f, Mamma, "A heart! So you're alive. That's all I need.", heart: 1),
            new Message(1, 20f, Mamma, "Two days now. I'll stop asking. Send something when you can.", heart: -1),
            new Message(2, 19.5f, Mamma, "Pappa found the old road map from when we drove to Åre. He's looking for your valley with a magnifying glass."),
            new Message(3, 12.4f, Group, "Ali: Volvo said no. Again. lol"),
            new Message(3, 12.45f, Group, "Sara: their loss"),
            new Message(3, 21.2f, Elin, "i found ur valley on google earth. it's literally just trees"),
            new Message(4, 17.3f, Mamma, "Friday! What do you eat up there? There's no shop, is there?"),
            new Message(4, 22.1f, Group, "Johan: pub? oh right, Oskar lives in a forest now"),
            new Message(5, 11.2f, Elin, "im studying in ur room. ur bed is better. dont be mad"),
            new Message(6, 18.8f, Mamma, "Sunday dinner without you. Pappa made kåldolmar anyway, there's a box in the freezer for you."),

            // The second week.
            new Message(7, 9f, PostNord, "Reminder: parcel 00370 4417 5521 goes back to the sender on 18 Nov."),
            new Message(7, 18.2f, Group, "Sara: your mum told mine you work for Halcrest?? the American company that's selling off all the masts?"),
            new Message(8, 20.3f, Elin, "send a pic of a tower pls. for my friends. they think ur making it up"),
            new Message(9, 7.4f, Mamma, "It said minus fifteen in Östersund on the news. Are you wearing the socks?"),
            new Message(10, 21f, Telia, "Missed call: Pappa, last at 20:41. Call 2222 for voicemail."),
            new Message(11, 16.1f, Group, "Johan: julbord list is final, 14 people. Oskar, in or out?"),
            new Message(12, 10.4f, Elin, "mamma says ur home for christmas. r u?"),
            new Message(13, 19.8f, Mamma, "I can see that you read them. That's enough for me. Sleep well.", heart: 1),
            new Message(13, 19.8f, Mamma, "Elin says you're fine. I'll believe her.", heart: -1),
            new Message(14, 9.2f, PostNord, "Parcel 00370 4417 5521 has been returned to the sender."),

            // Towards Christmas: fewer, and further apart.
            new Message(18, 22.5f, Group, "Ali: GOT IT. Saab, Linköping!!! drinks on me"),
            new Message(20, 19f, Mamma, "Advent soon. I bought a star for your window, you can put it up when you're home."),
            new Message(22, 20.4f, Elin, "do u see northern lights there"),
            new Message(24, 20.1f, Telia, "Missed calls: Mamma (3), last at 19:55. Call 2222 for voicemail."),
            new Message(25, 12.2f, Group, "Johan: julbord deposit, 300 kr to my Swish by Friday"),
            new Message(27, 18.9f, Mamma, "First Advent. We lit the first candle. Pappa says hi."),
            new Message(31, 21.3f, Elin, "failed the chem test. dont tell mamma"),
            new Message(34, 19f, Mamma, "Second Advent. Two weeks left! We'll pick you up at Centralen, just say which train."),
            new Message(39, 7.9f, Elin, "LUCIA! i was a tärna. mamma took about 400 photos, she'll send them"),
            new Message(39, 23.4f, Group, "Sara: julbord was amazing. we missed you Oskar"),
            new Message(41, 19.1f, Mamma, "Third Advent. Is it very dark there? Here it's dark by half past three."),
            new Message(44, 15f, Group, "Ali: when are you back? New Year's at mine"),
            new Message(45, 18.2f, Elin, "u better bring me something from the north"),
        };
    }
}
