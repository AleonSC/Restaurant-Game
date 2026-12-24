// Plays every day many times at different skill levels, to tune the difficulty without opening Unity:
//   dotnet run -c Release --project Tools/Balance
using System;
using System.Linq;
using ManagerOnDuty;

int runs = args.Length > 0 ? int.Parse(args[0]) : 60;
var players = new (string name, float smarts, float thinking)[] { ("does nothing", 0, 0), ("new player", .5f, 1.5f), ("decent player", .8f, .9f), ("great player", .97f, .45f) };
var perkOrder = new[] { "shoes", "basket", "signs", "mints", "cams" };
var jobs = (from p in players from day in Enumerable.Range(0, Content.Days.Length) select (p, day)).ToArray();
var rows = jobs.AsParallel().AsOrdered().Select(j => Play(j.p, j.day)).ToArray();
for (int i = 0; i < rows.Length; i++) Console.WriteLine((jobs[i].day == 0 ? $"\n{jobs[i].p.name}\n" : "") + rows[i]);

string Play((string name, float smarts, float thinking) p, int day)
{
    double rating = 0, closed = 0, served = 0, lost = 0, talks = 0, secs = 0, cash = 0;
    for (int i = 0; i < runs; i++)
    {
        var s = new Shift(day, 0, p.thinking > 0 ? perkOrder.Take(day) : new string[0], 4, id => id, i * 7919 + day);
        var bot = new AutoManager(s, p.smarts, p.thinking, i);
        while (s.result == ShiftResult.Running && s.time < 500)
        {
            s.events.Clear(); s.Step(1 / 20f);
            if (p.thinking > 0) bot.Step(1 / 20f);
        }
        if (s.time >= 500) throw new Exception("shift never ended");
        rating += s.rating; closed += s.result == ShiftResult.Closed ? 1 : 0; served += s.served; lost += s.lost; talks += s.talks; secs += s.time; cash += s.cash;
    }
    return $"  {Content.Days[day].name,-10} rating {rating / runs:0.0}  shut down {closed / runs,4:0%}  served {served / runs,5:0.0}  walked out {lost / runs,4:0.0}  talks {talks / runs,4:0.0}  {secs / runs,4:0}s  ${cash / runs:0}";
}
