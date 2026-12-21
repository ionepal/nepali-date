// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Render tests of IoNepal.NepaliDate.Blazor (PICKER-SPEC §6) with Microsoft.AspNetCore.Components.Web.HtmlRenderer.
// No test framework: prints PASS/FAIL lines and a summary; exit code 1 on any failure.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace BlazorPickerTests
{
    /// <summary>Renders whatever RenderFragment it is given.</summary>
    internal sealed class Host : IComponent
    {
        private RenderHandle _handle;
        public void Attach(RenderHandle renderHandle) => _handle = renderHandle;
        public Task SetParametersAsync(ParameterView parameters)
        {
            var content = parameters.GetValueOrDefault<RenderFragment>("Content");
            if (content != null) _handle.Render(content);
            return Task.CompletedTask;
        }
    }

    internal sealed class Model
    {
        public NepaliDate? Date { get; set; }
    }

    internal static class Program
    {
        private static int _pass, _fail;
        private static HtmlRenderer _renderer = null!;
        private static readonly NepaliDate Today = NepaliDate.Of(2082, 1, 3);

        private static void Check(string name, bool ok, string detail = "")
        {
            if (ok) { _pass++; Console.WriteLine("PASS " + name); }
            else { _fail++; Console.WriteLine("FAIL " + name + (detail.Length > 0 ? "  -- " + detail : "")); }
        }

        private static void Eq<T>(string name, T actual, T expected) =>
            Check(name, EqualityComparer<T>.Default.Equals(actual, expected), $"expected <{expected}>, got <{actual}>");

        private static RenderFragment Comp<T>(Dictionary<string, object?> p, Action<T>? capture = null, EditContext? ctx = null) where T : IComponent
        {
            void Inner(RenderTreeBuilder b)
            {
                b.OpenComponent<T>(10);

                foreach (var kv in p) b.AddComponentParameter(11, kv.Key, kv.Value);
                if (capture != null) b.AddComponentReferenceCapture(500, o => capture((T)o));
                b.CloseComponent();
            }
            return b =>
            {
                if (ctx == null) { Inner(b); return; }
                b.OpenComponent<CascadingValue<EditContext>>(0);
                b.AddComponentParameter(1, "Value", ctx);
                b.AddComponentParameter(2, "ChildContent", (RenderFragment)Inner);
                b.CloseComponent();
            };
        }

        /// <summary>A rendered component that can be driven and re-read.</summary>
        private sealed class Rendered<T> where T : IComponent
        {
            public HtmlRootComponent Root;
            public T Instance = default!;
            public Rendered(HtmlRootComponent root) { Root = root; }
            public string Html() => _renderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(Root.ToHtmlString())).GetAwaiter().GetResult();
            public void Do(Func<T, Task> action)
            {
                _renderer.Dispatcher.InvokeAsync(async () => { await action(Instance); await Root.QuiescenceTask; }).GetAwaiter().GetResult();
            }
        }

        private static Rendered<T> Render<T>(Dictionary<string, object?> p, EditContext? ctx = null) where T : IComponent
        {
            Rendered<T>? r = null;
            T captured = default!;
            var fragment = Comp<T>(p, c => captured = c, ctx);
            _renderer.Dispatcher.InvokeAsync(async () =>
            {
                var root = await _renderer.RenderComponentAsync<Host>(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Content"] = fragment }));
                await root.QuiescenceTask;
                r = new Rendered<T>(root);
            }).GetAwaiter().GetResult();
            r!.Instance = captured;
            return r;
        }

        private static string Calendar(Dictionary<string, object?> p)
        {
            if (!p.ContainsKey("Today")) p["Today"] = (NepaliDate?)Today;
            return Render<NepaliCalendar>(p).Html();
        }

        private static Dictionary<string, object?> P(params (string, object?)[] items)
        {
            var d = new Dictionary<string, object?>();
            foreach (var (k, v) in items) d[k] = v;
            return d;
        }

        private static readonly Regex CellRx = new Regex("<div class=\"(np-day[^\"]*)\"([^>]*)>", RegexOptions.Compiled);

        private sealed class Cell
        {
            public string Classes = "";
            public string Attrs = "";
            public bool Has(string cls) => (" " + Classes + " ").Contains(" " + cls + " ");
            public string? Attr(string name)
            {
                var m = Regex.Match(Attrs, "\\s" + Regex.Escape(name) + "=\"([^\"]*)\"");
                return m.Success ? m.Groups[1].Value : null;
            }
        }

        private static List<Cell> Cells(string html) =>
            CellRx.Matches(html).Cast<Match>().Select(m => new Cell { Classes = m.Groups[1].Value, Attrs = m.Groups[2].Value }).ToList();

        private static Cell? CellOf(string html, string iso) => Cells(html).FirstOrDefault(c => c.Attr("data-iso") == iso);

        private static List<string> Weekdays(string html) =>
            Regex.Matches(html, "role=\"columnheader\"[^>]*>([^<]*)</div>").Cast<Match>().Select(m => m.Groups[1].Value).ToList();

        private static string? Title(string html)
        {
            var m = Regex.Match(html, "<span class=\"np-title-text\"[^>]*>([^<]*)</span>");
            return m.Success ? m.Groups[1].Value : null;
        }

        private static string? InputValue(string html)
        {
            var m = Regex.Match(html, "<input[^>]*\\svalue=\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        private static string InputTag(string html)
        {
            var m = Regex.Match(html, "<input[^>]*>");
            return m.Success ? m.Value : "";
        }

        public static int Main()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            var provider = services.BuildServiceProvider();
            using (_renderer = new HtmlRenderer(provider, provider.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance))
            {
                GridTests();
                LanguageTests();
                LimitTests();
                MarkerTests();
                ThemeTests();
                InteractionTests();
                RangeTests();
                PickerTests();
                RangePickerTests();
                ConversionTests();
            }
            Console.WriteLine($"PASS: {_pass} FAIL: {_fail}");
            return _fail == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------ grid

        private static void GridTests()
        {
            // 2082 Baisakh 1 is a Monday (weekday 1).
            Eq("2082-01-01 is Monday", NepaliDate.Of(2082, 1, 1).Weekday, 1);
            string[] en = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            for (int fdow = 0; fdow <= 6; fdow++)
            {
                var html = Calendar(P(("Value", (NepaliDate?)NepaliDate.Of(2082, 1, 1)), ("FirstDayOfWeek", fdow), ("Language", "en")));
                var cells = Cells(html);
                Eq($"fdow {fdow}: 42 cells", cells.Count, 42);
                int first = cells.FindIndex(c => !c.Has("np-other-month"));
                Eq($"fdow {fdow}: 1 Baisakh in column {(1 - fdow + 7) % 7}", first, (1 - fdow + 7) % 7);
                Eq($"fdow {fdow}: first cell iso", cells[first].Attr("data-iso"), "2082-01-01");
                var wd = Weekdays(html);
                Eq($"fdow {fdow}: first weekday header", wd.FirstOrDefault(), en[fdow]);
                Eq($"fdow {fdow}: 7 headers", wd.Count, 7);
            }
            var plain = Calendar(P(("Value", (NepaliDate?)NepaliDate.Of(2082, 1, 1)), ("Language", "en")));
            Check("grid role", plain.Contains("role=\"grid\""));
            Check("rows have role=row", Regex.Matches(plain, "role=\"row\"").Count == 7);
            Check("gridcells", Regex.Matches(plain, "role=\"gridcell\"").Count == 42);
            Check("grid labelled by title", Regex.IsMatch(plain, "aria-labelledby=\"(np-\\d+-title)\"") &&
                plain.Contains("id=\"" + Regex.Match(plain, "aria-labelledby=\"(np-\\d+-title)\"").Groups[1].Value + "\""));
            Check("one focusable day (roving tabindex)", Regex.Matches(plain, "class=\"np-day[^\"]*\"[^>]*tabindex=\"0\"").Count == 1);
            Check("inline root classes", plain.Contains("class=\"np-root np-inline-mode\""));
            Check("calendar group label", plain.Contains("role=\"group\" aria-label=\"Calendar\""));
            Check("prev/next labels", plain.Contains("aria-label=\"Previous month\"") && plain.Contains("aria-label=\"Next month\""));
            Check("today button (default on)", plain.Contains("np-today-btn") && plain.Contains(">Today</button>"));
            Check("no clear button by default", !plain.Contains("np-clear-btn"));
            var hidden = Calendar(P(("Value", (NepaliDate?)NepaliDate.Of(2082, 1, 1)), ("ShowOtherMonths", false), ("Language", "en")));
            var hc = Cells(hidden);
            Check("ShowOtherMonths=false hides leading day", hc[0].Has("np-hidden") && hc[0].Attr("aria-hidden") == "true");
            Check("hidden cells have no label", !hidden.Contains("data-iso=\"2081-12-30\""));
            var weekend = Cells(plain);
            Check("Saturday weekend by default", CellOf(plain, "2082-01-06")!.Has("np-weekend") && !CellOf(plain, "2082-01-07")!.Has("np-weekend"));
            var we2 = Calendar(P(("Value", (NepaliDate?)NepaliDate.Of(2082, 1, 1)), ("WeekendDays", new[] { 0, 6 }), ("Language", "en")));
            Check("WeekendDays {0,6}", CellOf(we2, "2082-01-07")!.Has("np-weekend") && CellOf(we2, "2082-01-06")!.Has("np-weekend"));
            Check("weekend header class", Regex.Matches(we2, "np-weekday np-weekend").Count == 2);
            Check("cells count sanity", weekend.Count == 42);
        }

        private static void LanguageTests()
        {
            var v = (NepaliDate?)NepaliDate.Of(2082, 1, 1);
            var en = Calendar(P(("Value", v), ("Language", "en")));
            var ne = Calendar(P(("Value", v)));
            var hi = Calendar(P(("Value", v), ("Language", "hi")));
            Eq("en headers", string.Join(",", Weekdays(en)), "Sun,Mon,Tue,Wed,Thu,Fri,Sat");
            Eq("ne headers (default language)", string.Join(",", Weekdays(ne)), "आइत,सोम,मङ्गल,बुध,बिही,शुक्र,शनि");
            Eq("hi headers", string.Join(",", Weekdays(hi)), "रवि,सोम,मंगल,बुध,गुरु,शुक्र,शनि");
            Eq("en title", Title(en), "Baisakh 2082");
            Eq("ne title (Devanagari digits)", Title(ne), "वैशाख २०८२");
            Eq("hi title", Title(hi), "वैशाख २०८२");
            Check("en day digits ASCII", en.Contains("<span class=\"np-day-num\">15</span>"));
            Check("ne day digits Devanagari", ne.Contains("<span class=\"np-day-num\">१५</span>"));
            var enDeva = Calendar(P(("Value", v), ("Language", "en"), ("DevanagariDigits", (bool?)true)));
            Check("en + DevanagariDigits=true", enDeva.Contains("<span class=\"np-day-num\">१५</span>") && Title(enDeva) == "Baisakh २०८२");
            var neAscii = Calendar(P(("Value", v), ("DevanagariDigits", (bool?)false)));
            Check("ne + DevanagariDigits=false", neAscii.Contains("<span class=\"np-day-num\">15</span>") && Title(neAscii) == "वैशाख 2082");
            Check("en accessible name", CellOf(en, "2082-01-01")!.Attr("aria-label")!.StartsWith("Monday, 1 Baisakh 2082", StringComparison.Ordinal));
            Eq("en accessible name of plain day", CellOf(en, "2082-01-02")!.Attr("aria-label"), "Tuesday, 2 Baisakh 2082");
            Eq("ne accessible name", CellOf(ne, "2082-01-02")!.Attr("aria-label"), "मङ्गलबार, २ वैशाख २०८२");
            Eq("hi accessible name", CellOf(hi, "2082-01-02")!.Attr("aria-label"), "मंगलवार, २ वैशाख २०८२");
            Check("ne buttons", ne.Contains(">आज</button>") && ne.Contains("aria-label=\"अघिल्लो महिना\""));
            Check("hi buttons", hi.Contains(">आज</button>") && hi.Contains("aria-label=\"पिछला महीना\""));
            Check("ne group label", ne.Contains("aria-label=\"पात्रो\""));
            var unknown = Calendar(P(("Value", v), ("Language", "xx")));
            Eq("unknown language falls back to ne", Title(unknown), "वैशाख २०८२");
            Check("weekday header long name", en.Contains("aria-label=\"Monday\" title=\"Monday\""));
        }

        private static void LimitTests()
        {
            var v = (NepaliDate?)NepaliDate.Of(2082, 1, 15);
            var html = Calendar(P(("Value", v), ("Language", "en"), ("MinDate", (NepaliDate?)NepaliDate.Of(2082, 1, 10)), ("MaxDate", (NepaliDate?)NepaliDate.Of(2082, 1, 20))));
            var before = CellOf(html, "2082-01-05")!;
            Check("before MinDate disabled", before.Has("np-disabled") && before.Attr("aria-disabled") == "true");
            Check("disabled name says unavailable", before.Attr("aria-label")!.EndsWith(", unavailable", StringComparison.Ordinal));
            Check("after MaxDate disabled", CellOf(html, "2082-01-25")!.Has("np-disabled"));
            Check("inside limits enabled", !CellOf(html, "2082-01-12")!.Has("np-disabled") && CellOf(html, "2082-01-12")!.Attr("aria-disabled") == null);
            Check("MinDate itself enabled", !CellOf(html, "2082-01-10")!.Has("np-disabled"));
            Check("prev disabled at min month", Regex.IsMatch(html, "class=\"np-nav np-prev\" disabled"));
            Check("next disabled at max month", Regex.IsMatch(html, "class=\"np-nav np-next\" disabled"));
            var sat = Calendar(P(("Value", v), ("Language", "en"), ("IsDateDisabled", (Func<NepaliDate, bool>)(d => d.Weekday == 6))));
            Check("IsDateDisabled Saturday", CellOf(sat, "2082-01-06")!.Has("np-disabled") && CellOf(sat, "2082-01-06")!.Attr("aria-disabled") == "true");
            Check("IsDateDisabled others enabled", !CellOf(sat, "2082-01-07")!.Has("np-disabled"));
            var boom = Calendar(P(("Value", v), ("Language", "en"), ("IsDateDisabled", (Func<NepaliDate, bool>)(d => throw new InvalidOperationException()))));
            Check("throwing IsDateDisabled = disabled", CellOf(boom, "2082-01-07")!.Has("np-disabled"));
            // initial month: today clamped to the limits
            var clamped = Calendar(P(("Language", "en"), ("MinDate", (NepaliDate?)NepaliDate.Of(2083, 5, 1))));
            Eq("no value: today clamped to MinDate month", Title(clamped), "Bhadra 2083");
        }

        private static void MarkerTests()
        {
            var v = (NepaliDate?)NepaliDate.Of(2082, 1, 15);
            var html = Calendar(P(("Value", v), ("Language", "en")));
            var sel = CellOf(html, "2082-01-15")!;
            Check("selected class", sel.Has("np-selected") && sel.Attr("aria-selected") == "true");
            Check("selected focused", sel.Has("np-focused") && sel.Attr("tabindex") == "0");
            Check("selected name", sel.Attr("aria-label") == "Monday, 15 Baisakh 2082, selected");
            Check("others not selected", CellOf(html, "2082-01-14")!.Attr("aria-selected") == "false");
            var today = CellOf(html, "2082-01-03")!;
            Check("today class", today.Has("np-today") && today.Attr("aria-current") == "date");
            Check("today name", today.Attr("aria-label") == "Wednesday, 3 Baisakh 2082, Today");
            var ad = Calendar(P(("Value", v), ("Language", "en"), ("ShowAdDates", true)));
            Check("AD title", ad.Contains("<span class=\"np-ad-title\">Apr–May 2025</span>"));
            var c1 = CellOf(ad, "2082-01-01")!;
            Check("AD day class", c1.Has("np-has-ad"));
            Check("AD day number (2025-04-14)", Regex.IsMatch(ad, "data-iso=\"2082-01-01\"[^>]*><span class=\"np-day-num\">1</span><span class=\"np-day-ad\">14</span>"));
            var adNe = Calendar(P(("Value", v), ("ShowAdDates", true)));
            Check("AD title ne", adNe.Contains("<span class=\"np-ad-title\">अप्रिल–मे २०२५</span>"));
            Check("no AD by default", !html.Contains("np-day-ad"));
            var dec = Calendar(P(("Value", v), ("Language", "en"), ("DayDecorator", (Func<NepaliDate, NepaliDayDecoration?>)(d =>
                d.Day == 10 ? new NepaliDayDecoration { Label = "★", DotColor = "#ff0000", CssClass = "holiday bad\"class", Tooltip = "Festival", Style = "font-weight: 700" } : null))));
            var d10 = CellOf(dec, "2082-01-10")!;
            Check("decoration class", d10.Has("holiday") && d10.Has("np-has-label") && !d10.Classes.Contains("bad"));
            Check("decoration tooltip", d10.Attr("title") == "Festival" && d10.Attr("aria-label")!.EndsWith(", Festival", StringComparison.Ordinal));
            Check("decoration style", d10.Attr("style") == "font-weight: 700");
            Check("decoration label + dot", dec.Contains("<span class=\"np-day-label\">★</span>") && dec.Contains("style=\"background: #ff0000\""));
            var clear = Calendar(P(("Value", v), ("Language", "en"), ("ShowClearButton", true), ("ShowTodayButton", false)));
            Check("clear button, no today button", clear.Contains(">Clear</button>") && !clear.Contains("np-today-btn"));
            var none = Calendar(P(("Value", v), ("Language", "en"), ("ShowTodayButton", false)));
            Check("no footer without buttons", !none.Contains("np-footer"));
            var dis = Calendar(P(("Value", v), ("Language", "en"), ("Disabled", true)));
            Check("disabled calendar", dis.Contains("np-is-disabled") && dis.Contains("aria-disabled=\"true\"") && !Regex.IsMatch(dis, "class=\"np-day[^\"]*\"[^>]*tabindex=\"0\""));
            var ro = Calendar(P(("Value", v), ("Language", "en"), ("ReadOnly", true)));
            Check("read-only calendar", ro.Contains("np-is-readonly") && ro.Contains("aria-readonly=\"true\""));
        }

        private static void ThemeTests()
        {
            var v = (NepaliDate?)NepaliDate.Of(2082, 1, 15);
            Check("light theme default", Calendar(P(("Value", v))).Contains("class=\"np-root np-inline-mode\""));
            Check("dark theme class", Calendar(P(("Value", v), ("Theme", NepaliPickerTheme.Dark))).Contains("class=\"np-root np-inline-mode np-dark\""));
            Check("auto theme class", Calendar(P(("Value", v), ("Theme", NepaliPickerTheme.Auto))).Contains("np-auto"));
            var custom = Calendar(P(("Value", v), ("CustomTheme", new NepaliPickerThemeOptions { PrimaryColor = "#b00020", CellSize = 44, FontFamily = "Mukta", Shadow = "none" }), ("Style", "margin: 4px")));
            Check("custom theme variables", custom.Contains("style=\"--np-primary: #b00020; --np-cell-size: 44px; --np-font-family: Mukta; --np-shadow: none; margin: 4px\""));
            var cls = Calendar(P(("Value", v), ("Class", "my-cal"), ("id", "cal1"), ("aria-label", "Birthday")));
            Check("Class and attributes", cls.Contains("class=\"np-root np-inline-mode my-cal\"") && cls.Contains("id=\"cal1\"") && cls.Contains("aria-label=\"Birthday\""));
            Eq("ToCss strips ';'", new NepaliPickerThemeOptions { TextColor = "red; x: y" }.ToCss(), "--np-text: red x: y;");
        }

        // ------------------------------------------------------------ interaction (drives the component's handlers)

        private static void InteractionTests()
        {
            NepaliDate? changed = null;
            int changes = 0, commits = 0;
            var months = new List<NepaliMonthChangedEventArgs>();
            var r = Render<NepaliCalendar>(P(("Language", "en"), ("Today", (NepaliDate?)Today), ("Value", (NepaliDate?)NepaliDate.Of(2082, 12, 28)),
                ("ValueChanged", EventCallback.Factory.Create<NepaliDate?>(new object(), d => { changed = d; changes++; })),
                ("MonthChanged", EventCallback.Factory.Create<NepaliMonthChangedEventArgs>(new object(), m => months.Add(m))),
                ("Committed", EventCallback.Factory.Create(new object(), () => commits++))));
            Eq("start month", Title(r.Html()), "Chaitra 2082");
            r.Do(c => c.KeyAsync("ArrowRight", false));
            Eq("ArrowRight focus", r.Instance.FocusedDay, NepaliDate.Of(2082, 12, 29));
            Check("focused cell rendered", CellOf(r.Html(), "2082-12-29")!.Has("np-focused"));
            r.Do(c => c.KeyAsync("ArrowDown", false));
            Eq("ArrowDown crosses into next year", r.Instance.FocusedDay, NepaliDate.Of(2082, 12, 29).PlusDays(7));
            Eq("month follows focus", Title(r.Html()), "Baisakh 2083");
            r.Do(c => c.KeyAsync("PageUp", false));
            Eq("PageUp month", r.Instance.FocusedDay.Month, 12);
            r.Do(c => c.KeyAsync("PageUp", true));
            Eq("Shift+PageUp year", r.Instance.FocusedDay.Year, 2081);
            r.Do(c => c.KeyAsync("Home", false));
            Eq("Home = Sunday (fdow 0)", r.Instance.FocusedDay.Weekday, 0);
            r.Do(c => c.KeyAsync("End", false));
            Eq("End = Saturday", r.Instance.FocusedDay.Weekday, 6);
            months.Clear();
            var nav = Render<NepaliCalendar>(P(("Language", "en"), ("Today", (NepaliDate?)Today), ("Value", (NepaliDate?)NepaliDate.Of(2082, 12, 28)),
                ("MonthChanged", EventCallback.Factory.Create<NepaliMonthChangedEventArgs>(new object(), m => months.Add(m)))));
            nav.Do(c => c.NextAsync());
            Eq("next across year end", Title(nav.Html()), "Baisakh 2083");
            Check("MonthChanged raised", months.Count == 1 && months[0].Year == 2083 && months[0].Month == 1);
            nav.Do(c => c.PreviousAsync());
            Eq("previous across year end", Title(nav.Html()), "Chaitra 2082");
            Check("MonthChanged raised again", months.Count == 2 && months[1].Month == 12);
            Eq("back on the value month, focus on the value", nav.Instance.FocusedDay, NepaliDate.Of(2082, 12, 28));
            var target = r.Instance.FocusedDay;
            r.Do(c => c.KeyAsync("Enter", false));
            Eq("Enter selects focused day", changed, (NepaliDate?)target);
            Check("Committed raised", commits == 1);
            r.Do(c => c.ClickDayAsync(NepaliDate.Of(2082, 1, 1)));
            Eq("click selects day", changed, (NepaliDate?)NepaliDate.Of(2082, 1, 1));
            Eq("click on other month shows it", Title(r.Html()), "Baisakh 2082");
            r.Do(c => c.TitleAsync());
            var mh = r.Html();
            Check("title opens month list", mh.Contains("np-month-grid") && Regex.Matches(mh, "class=\"np-month[ \"]").Count == 12);
            Eq("month list title = year", Title(mh), "2082");
            Check("month list prev label", mh.Contains("aria-label=\"Previous year\""));
            r.Do(c => c.TitleAsync());
            var yh = r.Html();
            Check("year list", yh.Contains("np-year-grid") && Regex.Matches(yh, "class=\"np-year[ \"]").Count == 20);
            r.Do(c => c.PickListItemAsync(2090));
            Check("pick year -> month list", r.Html().Contains("np-month-grid") && Title(r.Html()) == "2090");
            r.Do(c => c.KeyAsync("Escape", false));
            r.Do(c => c.EscapeAsync());
            Eq("Escape closes list", r.Instance.View.ToString(), "Days");
            r.Do(c => c.TitleAsync());
            r.Do(c => c.PickListItemAsync(5));
            Eq("pick month", Title(r.Html()), "Bhadra 2090");
            r.Do(c => c.TodayAsync());
            Eq("Today button selects today", changed, (NepaliDate?)Today);
            Eq("Today shows its month", Title(r.Html()), "Baisakh 2082");

            // disabled days cannot be chosen by click or keyboard
            changes = 0;
            var lim = Render<NepaliCalendar>(P(("Language", "en"), ("Today", (NepaliDate?)Today), ("Value", (NepaliDate?)NepaliDate.Of(2082, 1, 12)),
                ("MinDate", (NepaliDate?)NepaliDate.Of(2082, 1, 10)), ("MaxDate", (NepaliDate?)NepaliDate.Of(2082, 2, 5)),
                ("IsDateDisabled", (Func<NepaliDate, bool>)(d => d.Day == 13)),
                ("ValueChanged", EventCallback.Factory.Create<NepaliDate?>(new object(), d => { changed = d; changes++; }))));
            lim.Do(c => c.ClickDayAsync(NepaliDate.Of(2082, 1, 5)));
            lim.Do(c => c.ClickDayAsync(NepaliDate.Of(2082, 1, 13)));
            Eq("disabled click ignored", changes, 0);
            lim.Do(c => c.KeyAsync("ArrowLeft", false));
            lim.Do(c => c.KeyAsync("ArrowLeft", false));
            lim.Do(c => c.KeyAsync("ArrowLeft", false));
            Eq("keyboard stops at MinDate", lim.Instance.FocusedDay, NepaliDate.Of(2082, 1, 10));
            lim.Do(c => c.KeyAsync("PageDown", true));
            Eq("Shift+PageDown clamped to MaxDate", lim.Instance.FocusedDay, NepaliDate.Of(2082, 2, 5));
            lim.Do(c => c.NextAsync());
            Eq("navigation stops at max month", Title(lim.Html()), "Jestha 2082");
            var ro = Render<NepaliCalendar>(P(("Language", "en"), ("Today", (NepaliDate?)Today), ("ReadOnly", true),
                ("ValueChanged", EventCallback.Factory.Create<NepaliDate?>(new object(), d => { changes++; }))));
            ro.Do(c => c.ClickDayAsync(NepaliDate.Of(2082, 1, 5)));
            ro.Do(c => c.KeyAsync("Enter", false));
            Eq("read-only: no selection", changes, 0);
        }

        private static void RangeTests()
        {
            NepaliDate? s = null, e = null;
            var ranges = new List<NepaliDateRange>();
            int commits = 0;
            var r = Render<NepaliCalendar>(P(("Language", "en"), ("Today", (NepaliDate?)Today), ("Mode", NepaliPickerMode.Range),
                ("RangeStartChanged", EventCallback.Factory.Create<NepaliDate?>(new object(), d => s = d)),
                ("RangeEndChanged", EventCallback.Factory.Create<NepaliDate?>(new object(), d => e = d)),
                ("RangeChanged", EventCallback.Factory.Create<NepaliDateRange>(new object(), x => ranges.Add(x))),
                ("Committed", EventCallback.Factory.Create(new object(), () => commits++))));
            Check("range grid multiselectable", r.Html().Contains("aria-multiselectable=\"true\""));
            r.Do(c => c.ClickDayAsync(NepaliDate.Of(2082, 1, 15)));
            Check("first click sets start", s == NepaliDate.Of(2082, 1, 15) && e == null && commits == 0);
            r.Do(c => c.ClickDayAsync(NepaliDate.Of(2082, 1, 10)));
            Check("second click before start swaps", s == NepaliDate.Of(2082, 1, 10) && e == NepaliDate.Of(2082, 1, 15) && commits == 1);
            var html = r.Html();
            Check("range start/end classes", CellOf(html, "2082-01-10")!.Has("np-range-start") && CellOf(html, "2082-01-15")!.Has("np-range-end"));
            Check("in-range days", CellOf(html, "2082-01-12")!.Has("np-in-range") && CellOf(html, "2082-01-12")!.Attr("aria-selected") == "true");
            Check("outside range", !CellOf(html, "2082-01-16")!.Has("np-in-range"));
            Check("range names", CellOf(html, "2082-01-10")!.Attr("aria-label")!.Contains("start of range") && CellOf(html, "2082-01-15")!.Attr("aria-label")!.Contains("end of range"));
            r.Do(c => c.ClickDayAsync(NepaliDate.Of(2082, 1, 20)));
            Check("third click starts new range", s == NepaliDate.Of(2082, 1, 20) && e == null);
            Check("RangeChanged raised 3 times", ranges.Count == 3 && ranges[1].IsComplete);
            var bound = Calendar(P(("Language", "en"), ("Mode", NepaliPickerMode.Range), ("RangeStart", (NepaliDate?)NepaliDate.Of(2082, 3, 9)), ("RangeEnd", (NepaliDate?)NepaliDate.Of(2082, 3, 2))));
            Check("range parameters ordered", CellOf(bound, "2082-03-02")!.Has("np-range-start") && CellOf(bound, "2082-03-09")!.Has("np-range-end"));
            Eq("range shows start month", Title(bound), "Asar 2082");
        }

        // ------------------------------------------------------------ field pickers

        private static Dictionary<string, object?> Bound(Model m, params (string, object?)[] items)
        {
            var d = P(items);
            d["Value"] = m.Date;
            d["ValueChanged"] = EventCallback.Factory.Create<NepaliDate?>(new object(), v => m.Date = v);
            d["ValueExpression"] = (Expression<Func<NepaliDate?>>)(() => m.Date);
            if (!d.ContainsKey("Today")) d["Today"] = (NepaliDate?)Today;
            return d;
        }

        private static void PickerTests()
        {
            var m = new Model { Date = NepaliDate.Of(2082, 1, 1) };
            var ne = Render<NepaliDatePicker>(Bound(m)).Html();
            Eq("ne field text", InputValue(ne), "१ वैशाख २०८२");
            Check("field root", ne.Contains("class=\"np-root np-popup-mode\""));
            Check("combobox", InputTag(ne).Contains("role=\"combobox\"") && InputTag(ne).Contains("aria-expanded=\"false\""));
            Check("popup closed", !ne.Contains("np-popup\""));
            Check("toggle label ne", ne.Contains("aria-label=\"पात्रो खोल्नुहोस्\""));
            Check("default accessible name", InputTag(ne).Contains("aria-label=\"मिति छान्नुहोस्\""));
            var en = Render<NepaliDatePicker>(Bound(m, ("Language", "en"))).Html();
            Eq("en field text", InputValue(en), "1 Baisakh 2082");
            var fmt = Render<NepaliDatePicker>(Bound(m, ("DisplayFormat", "yyyy-MM-dd"))).Html();
            Eq("DisplayFormat ne digits", InputValue(fmt), "२०८२-०१-०१");
            var fmtEn = Render<NepaliDatePicker>(Bound(m, ("DisplayFormat", "EEEE, d MMMM yyyy"), ("Language", "en"))).Html();
            Eq("DisplayFormat with weekday", InputValue(fmtEn), "Monday, 1 Baisakh 2082");
            var empty = new Model();
            var ph = Render<NepaliDatePicker>(Bound(empty, ("Language", "en"))).Html();
            Check("placeholder en", InputTag(ph).Contains("placeholder=\"Select date\"") && InputValue(ph) == "");
            var ph2 = Render<NepaliDatePicker>(Bound(empty, ("Placeholder", "YYYY-MM-DD"))).Html();
            Check("custom placeholder", InputTag(ph2).Contains("placeholder=\"YYYY-MM-DD\""));
            var dis = Render<NepaliDatePicker>(Bound(m, ("Disabled", true))).Html();
            Check("disabled field", InputTag(dis).Contains(" disabled") && dis.Contains("np-is-disabled"));
            var ro = Render<NepaliDatePicker>(Bound(m, ("ReadOnly", true))).Html();
            Check("read-only field", InputTag(ro).Contains(" readonly") && Regex.IsMatch(ro, "class=\"np-toggle\" tabindex=\"-1\" disabled"));
            var attrs = Render<NepaliDatePicker>(Bound(m, ("id", "dob"), ("class", "my-input"), ("DisplayName", "Date of birth"), ("ContainerClass", "wide"), ("ContainerStyle", "--np-primary: green"), ("Theme", NepaliPickerTheme.Dark))).Html();
            Check("id on input", InputTag(attrs).Contains("id=\"dob\""));
            Check("class on input with np-input", InputTag(attrs).Contains("class=\"np-input my-input"));
            Check("DisplayName as accessible name", InputTag(attrs).Contains("aria-label=\"Date of birth\""));
            Check("container class/style/theme", attrs.Contains("class=\"np-root np-popup-mode np-dark wide\" style=\"--np-primary: green\""));

            // popup
            var model = new Model { Date = NepaliDate.Of(2082, 4, 10) };
            int opens = 0, closes = 0;
            var p = Render<NepaliDatePicker>(Bound(model, ("Language", "en"),
                ("OnOpen", EventCallback.Factory.Create(new object(), () => opens++)),
                ("OnClose", EventCallback.Factory.Create(new object(), () => closes++))));
            p.Do(c => c.OpenAsync());
            var open = p.Html();
            Check("popup open", open.Contains("class=\"np-popup\"") && open.Contains("role=\"dialog\"") && InputTag(open).Contains("aria-expanded=\"true\""));
            Eq("popup shows value month", Title(open), "Shrawan 2082");
            Check("popup calendar has no own root", Regex.Matches(open, "np-root").Count == 1);
            Check("OnOpen", opens == 1);
            p.Do(c => c.CloseAsync());
            Check("OnClose", closes == 1 && !p.Html().Contains("class=\"np-popup\""));

            // typed input + validation inside an EditForm (EditContext)
            var fm = new Model();
            var ctx = new EditContext(fm);
            var t = Render<NepaliDatePicker>(Bound(fm, ("Language", "en"), ("MaxDate", (NepaliDate?)NepaliDate.Of(2082, 12, 30))), ctx);
            var field = FieldIdentifier.Create(() => fm.Date);
            t.Do(c => c.SetTextAsync("2082-13-40"));
            var bad = t.Html();
            Eq("invalid text message (en)", ctx.GetValidationMessages(field).FirstOrDefault(), "Enter a valid date, for example 2082-01-15");
            Check("invalid text kept in field", InputValue(bad) == "2082-13-40");
            Check("aria-invalid + invalid class", InputTag(bad).Contains("aria-invalid=\"true\"") && Regex.IsMatch(InputTag(bad), "class=\"np-input[^\"]*invalid"));
            Check("root invalid class", bad.Contains("np-is-invalid"));
            Check("no inline error inside EditForm", !bad.Contains("np-error-text"));
            Check("value unchanged on invalid", fm.Date == null);
            t.Do(c => c.SetTextAsync("2083-01-01"));
            Eq("out-of-limit message", ctx.GetValidationMessages(field).FirstOrDefault(), "This date cannot be chosen");
            t.Do(c => c.SetTextAsync("२०८२-०२-०५"));
            Eq("Devanagari typed date", fm.Date, (NepaliDate?)NepaliDate.Of(2082, 2, 5));
            Check("message cleared", !ctx.GetValidationMessages(field).Any());
            t.Do(c => c.SetTextAsync("15 Shrawan 2082"));
            Eq("month-name typed date", fm.Date, (NepaliDate?)NepaliDate.Of(2082, 4, 15));
            t.Do(c => c.SetTextAsync("2082/06/07"));
            Eq("slash typed date", fm.Date, (NepaliDate?)NepaliDate.Of(2082, 6, 7));
            t.Do(c => c.SetTextAsync(""));
            Eq("empty clears", fm.Date, (NepaliDate?)null);

            // Nepali message; standalone (no EditForm) shows the inline error
            var nm = new Model();
            var n = Render<NepaliDatePicker>(Bound(nm));
            n.Do(c => c.SetTextAsync("abc"));
            Eq("invalid text message (ne)", n.Instance.ErrorText, "सही मिति लेख्नुहोस्, जस्तै २०८२-०१-१५");
            Check("inline error without EditForm", n.Html().Contains("<div class=\"np-error-text\" role=\"alert\">सही मिति लेख्नुहोस्, जस्तै २०८२-०१-१५</div>"));
            var hm = new Model();
            var h = Render<NepaliDatePicker>(Bound(hm, ("Language", "hi")));
            h.Do(c => c.SetTextAsync("2082-02-40"));
            Eq("invalid text message (hi)", h.Instance.ErrorText, "सही तारीख लिखें, जैसे २०८२-०१-१५");
        }

        private static void RangePickerTests()
        {
            NepaliDate? s = null, e = null;
            var r = Render<NepaliDateRangePicker>(P(("Language", "en"), ("Today", (NepaliDate?)Today),
                ("RangeStart", (NepaliDate?)NepaliDate.Of(2082, 1, 1)), ("RangeEnd", (NepaliDate?)NepaliDate.Of(2082, 1, 5)),
                ("RangeStartChanged", EventCallback.Factory.Create<NepaliDate?>(new object(), d => s = d)),
                ("RangeEndChanged", EventCallback.Factory.Create<NepaliDate?>(new object(), d => e = d))));
            Eq("range field text", InputValue(r.Html()), "1 Baisakh 2082 – 5 Baisakh 2082");
            Check("range placeholder/label", InputTag(r.Html()).Contains("aria-label=\"Choose date range\""));
            r.Do(c => c.SetTextAsync("2082-01-15 – 2082-01-10"));
            Check("typed range ordered", s == NepaliDate.Of(2082, 1, 10) && e == NepaliDate.Of(2082, 1, 15));
            r.Do(c => c.SetTextAsync("2082-01-15/2082-01-20"));
            Check("typed ISO range", s == NepaliDate.Of(2082, 1, 15) && e == NepaliDate.Of(2082, 1, 20));
            r.Do(c => c.SetTextAsync("nonsense"));
            Check("typed invalid range", r.Instance.ErrorText == "Enter a valid date, for example 2082-01-15" && r.Html().Contains("np-error-text"));
            r.Do(c => c.OpenAsync());
            var html = r.Html();
            Check("range popup", html.Contains("aria-label=\"Choose date range\"") && html.Contains("aria-multiselectable=\"true\""));
            var ne = Render<NepaliDateRangePicker>(P(("RangeStart", (NepaliDate?)NepaliDate.Of(2082, 1, 1)), ("RangeEnd", (NepaliDate?)NepaliDate.Of(2082, 1, 5)))).Html();
            Eq("range field text ne", InputValue(ne), "१ वैशाख २०८२ – ५ वैशाख २०८२");
        }

        private static void ConversionTests()
        {
            DateTime? ad = new DateTime(2025, 4, 14);
            Eq("DateTime -> NepaliDate", ad.ToNepaliDate(), (NepaliDate?)NepaliDate.Of(2082, 1, 1));
            Eq("NepaliDate -> DateTime", ((NepaliDate?)NepaliDate.Of(2082, 1, 1)).ToDateTime(), (DateTime?)new DateTime(2025, 4, 14));
            DateOnly? d = new DateOnly(2025, 4, 14);
            Eq("DateOnly -> NepaliDate", d.ToNepaliDate(), (NepaliDate?)NepaliDate.Of(2082, 1, 1));
            Eq("NepaliDate -> DateOnly", ((NepaliDate?)NepaliDate.Of(2082, 1, 1)).ToDateOnly(), (DateOnly?)new DateOnly(2025, 4, 14));
            Eq("null stays null", ((DateTime?)null).ToNepaliDate(), (NepaliDate?)null);
        }
    }
}
