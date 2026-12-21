// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Runs the shared conformance vectors (../conformance/vectors.json) that every ionepal library must pass.

package nepalidate_test

import (
	"encoding/json"
	"errors"
	"math"
	"os"
	"path/filepath"
	"strconv"
	"strings"
	"testing"
	"time"

	nepalidate "github.com/ionepal/nepali-date/go"
)

type arithVector struct {
	Date   string `json:"date"`
	N      int    `json:"n"`
	Result string `json:"result"`
	Error  bool   `json:"error"`
}

type vectors struct {
	Version   string `json:"version"`
	Rule      string `json:"rule"`
	FirstYear int    `json:"firstYear"`
	LastYear  int    `json:"lastYear"`
	Min       string `json:"min"`
	Max       string `json:"max"`
	Names     struct {
		Months        map[string][]string `json:"months"`
		Weekdays      map[string][]string `json:"weekdays"`
		WeekdaysShort map[string][]string `json:"weekdaysShort"`
	} `json:"names"`
	YearStartJdn []int `json:"yearStartJdn"`
	Conversions  []struct {
		BS            string `json:"bs"`
		AD            string `json:"ad"`
		JDN           int    `json:"jdn"`
		Weekday       int    `json:"weekday"`
		DayOfYear     int    `json:"dayOfYear"`
		LengthOfMonth int    `json:"lengthOfMonth"`
		LengthOfYear  int    `json:"lengthOfYear"`
	} `json:"conversions"`
	InvalidBS  [][3]int      `json:"invalidBs"`
	InvalidAD  [][3]int      `json:"invalidAd"`
	PlusDays   []arithVector `json:"plusDays"`
	PlusMonths []arithVector `json:"plusMonths"`
	PlusYears  []arithVector `json:"plusYears"`
	WithMonth  []arithVector `json:"withMonth"`
	WithYear   []arithVector `json:"withYear"`
	Period     []struct {
		From        string `json:"from"`
		To          string `json:"to"`
		Years       int    `json:"years"`
		Months      int    `json:"months"`
		Days        int    `json:"days"`
		DaysUntil   int    `json:"daysUntil"`
		MonthsUntil int    `json:"monthsUntil"`
		YearsUntil  int    `json:"yearsUntil"`
	} `json:"period"`
	Fiscal []struct {
		FiscalYearStart *int   `json:"fiscalYearStart"`
		Start           string `json:"start"`
		End             string `json:"end"`
		Date            string `json:"date"`
		FiscalYear      int    `json:"fiscalYear"`
		FiscalQuarter   int    `json:"fiscalQuarter"`
		LabelEn         string `json:"labelEn"`
		LabelNe         string `json:"labelNe"`
	} `json:"fiscal"`
	Format []struct {
		Date    string `json:"date"`
		Pattern string `json:"pattern"`
		Lang    string `json:"lang"`
		Result  string `json:"result"`
		Error   bool   `json:"error"`
	} `json:"format"`
	Parse []struct {
		Text   string `json:"text"`
		Result string `json:"result"`
		Error  bool   `json:"error"`
	} `json:"parse"`
	MonthGrid []struct {
		Year  int     `json:"year"`
		Month int     `json:"month"`
		Weeks [][]int `json:"weeks"`
	} `json:"monthGrid"`
}

func load(t *testing.T) *vectors {
	t.Helper()
	raw, err := os.ReadFile(filepath.Join("..", "conformance", "vectors.json"))
	if err != nil {
		t.Fatalf("reading vectors: %v", err)
	}
	var v vectors
	if err := json.Unmarshal(raw, &v); err != nil {
		t.Fatalf("decoding vectors: %v", err)
	}
	return &v
}

// isLibraryError reports whether err wraps one of the package's sentinel errors.
func isLibraryError(err error) bool {
	return errors.Is(err, nepalidate.ErrOutOfRange) || errors.Is(err, nepalidate.ErrInvalidDate) ||
		errors.Is(err, nepalidate.ErrInvalidPattern) || errors.Is(err, nepalidate.ErrInvalidText)
}

func mustParse(t *testing.T, s string) nepalidate.Date {
	t.Helper()
	d, err := nepalidate.Parse(s)
	if err != nil {
		t.Fatalf("Parse(%q): %v", s, err)
	}
	return d
}

func iso(y, m, d int) string {
	p := func(n, w int) string {
		s := strconv.Itoa(n)
		for len(s) < w {
			s = "0" + s
		}
		return s
	}
	return p(y, 4) + "-" + p(m, 2) + "-" + p(d, 2)
}

func equalStrings(a, b []string) bool {
	if len(a) != len(b) {
		return false
	}
	for i := range a {
		if a[i] != b[i] {
			return false
		}
	}
	return true
}

func TestDataAndNames(t *testing.T) {
	v := load(t)
	if nepalidate.DataVersion != v.Version {
		t.Errorf("DataVersion = %q, want %q", nepalidate.DataVersion, v.Version)
	}
	if v.Rule != "" && nepalidate.CalendarRule != v.Rule {
		t.Errorf("CalendarRule = %q, want %q", nepalidate.CalendarRule, v.Rule)
	}
	got := [2]int{nepalidate.FirstYear, nepalidate.LastYear}
	want := [2]int{v.FirstYear, v.LastYear}
	if got != want {
		t.Errorf("year constants = %v, want %v", got, want)
	}
	if s := nepalidate.MinDate().String(); s != v.Min {
		t.Errorf("MinDate = %s, want %s", s, v.Min)
	}
	if s := nepalidate.MaxDate().String(); s != v.Max {
		t.Errorf("MaxDate = %s, want %s", s, v.Max)
	}
	if (nepalidate.Date{}) != nepalidate.MinDate() {
		t.Errorf("zero Date is not MinDate")
	}
	langs := map[string]nepalidate.Lang{"en": nepalidate.English, "ne": nepalidate.Nepali, "hi": nepalidate.Hindi}
	for code, lang := range langs {
		if !equalStrings(nepalidate.MonthNames(lang), v.Names.Months[code]) {
			t.Errorf("MonthNames(%s) = %v, want %v", code, nepalidate.MonthNames(lang), v.Names.Months[code])
		}
		if !equalStrings(nepalidate.WeekdayNames(lang), v.Names.Weekdays[code]) {
			t.Errorf("WeekdayNames(%s) = %v, want %v", code, nepalidate.WeekdayNames(lang), v.Names.Weekdays[code])
		}
		if !equalStrings(nepalidate.WeekdayShortNames(lang), v.Names.WeekdaysShort[code]) {
			t.Errorf("WeekdayShortNames(%s) = %v, want %v", code, nepalidate.WeekdayShortNames(lang), v.Names.WeekdaysShort[code])
		}
		parsed, err := nepalidate.ParseLang(code)
		if err != nil || parsed != lang {
			t.Errorf("ParseLang(%q) = %q, %v", code, parsed, err)
		}
	}
	if len(v.Names.Months) != 3 || len(v.Names.Weekdays) != 3 || len(v.Names.WeekdaysShort) != 3 {
		t.Errorf("vectors list names for other languages than en, ne and hi")
	}
	if _, err := nepalidate.ParseLang("fr"); !errors.Is(err, nepalidate.ErrInvalidText) {
		t.Errorf("ParseLang(fr) error = %v", err)
	}
	// MonthNames returns a copy.
	names := nepalidate.MonthNames(nepalidate.English)
	names[0] = "changed"
	if nepalidate.MonthNames(nepalidate.English)[0] != "Baisakh" {
		t.Errorf("MonthNames shares its backing array")
	}
}

func TestEveryYearStart(t *testing.T) {
	v := load(t)
	last := len(v.YearStartJdn) - 1
	for i, j := range v.YearStartJdn {
		if i < last {
			d, err := nepalidate.New(v.FirstYear+i, 1, 1)
			if err != nil {
				t.Fatalf("New(%d, 1, 1): %v", v.FirstYear+i, err)
			}
			if d.JDN() != j {
				t.Errorf("JDN of %d-01-01 = %d, want %d", v.FirstYear+i, d.JDN(), j)
			}
		} else if nepalidate.MaxDate().JDN()+1 != j {
			t.Errorf("MaxDate JDN + 1 = %d, want %d", nepalidate.MaxDate().JDN()+1, j)
		}
	}
}

func TestConversions(t *testing.T) {
	v := load(t)
	for _, c := range v.Conversions {
		d := mustParse(t, c.BS)
		parts := strings.Split(c.AD, "-")
		if len(parts) != 3 {
			t.Fatalf("bad AD vector %q", c.AD)
		}
		y, _ := strconv.Atoi(parts[0])
		m, _ := strconv.Atoi(parts[1])
		dd, _ := strconv.Atoi(parts[2])
		if d.JDN() != c.JDN {
			t.Errorf("%s: JDN = %d, want %d", c.BS, d.JDN(), c.JDN)
		}
		if ay, am, ad := d.AD(); iso(ay, am, ad) != c.AD {
			t.Errorf("%s: AD = %s, want %s", c.BS, iso(ay, am, ad), c.AD)
		}
		if f, err := nepalidate.FromAD(y, m, dd); err != nil || f.String() != c.BS {
			t.Errorf("FromAD(%s) = %v, %v; want %s", c.AD, f, err, c.BS)
		}
		if by, bm, bd, err := nepalidate.ADToBS(y, m, dd); err != nil || iso(by, bm, bd) != c.BS {
			t.Errorf("ADToBS(%s) = %s, %v; want %s", c.AD, iso(by, bm, bd), err, c.BS)
		}
		if ay, am, ad, err := nepalidate.BSToAD(d.Year(), d.Month(), d.Day()); err != nil || iso(ay, am, ad) != c.AD {
			t.Errorf("BSToAD(%s) = %s, %v; want %s", c.BS, iso(ay, am, ad), err, c.AD)
		}
		if f, err := nepalidate.FromJDN(c.JDN); err != nil || f != d {
			t.Errorf("FromJDN(%d) = %v, %v; want %s", c.JDN, f, err, c.BS)
		}
		got := [4]int{int(d.Weekday()), d.DayOfYear(), d.LengthOfMonth(), d.LengthOfYear()}
		want := [4]int{c.Weekday, c.DayOfYear, c.LengthOfMonth, c.LengthOfYear}
		if got != want {
			t.Errorf("%s: weekday, dayOfYear, lengthOfMonth, lengthOfYear = %v; want %v", c.BS, got, want)
		}
		if n, err := nepalidate.DaysInMonth(d.Year(), d.Month()); err != nil || n != c.LengthOfMonth {
			t.Errorf("DaysInMonth(%d, %d) = %d, %v", d.Year(), d.Month(), n, err)
		}
		if n, err := nepalidate.DaysInYear(d.Year()); err != nil || n != c.LengthOfYear {
			t.Errorf("DaysInYear(%d) = %d, %v", d.Year(), n, err)
		}
		// time.Time round trip keeps the same physical day.
		tm := d.Time(time.UTC)
		if back, err := nepalidate.FromTime(tm); err != nil || back != d {
			t.Errorf("FromTime(%s.Time()) = %v, %v", c.BS, back, err)
		}
		if c.JDN >= 2299161 && tm.Format("2006-01-02") != c.AD {
			t.Errorf("%s: Time() = %s, want %s", c.BS, tm.Format("2006-01-02"), c.AD)
		}
	}
	for _, b := range v.InvalidBS {
		if nepalidate.IsValid(b[0], b[1], b[2]) {
			t.Errorf("IsValid(%v) = true", b)
		}
		if _, err := nepalidate.New(b[0], b[1], b[2]); !isLibraryError(err) {
			t.Errorf("New(%v) error = %v", b, err)
		}
		if _, _, _, err := nepalidate.BSToAD(b[0], b[1], b[2]); !isLibraryError(err) {
			t.Errorf("BSToAD(%v) error = %v", b, err)
		}
	}
	for _, a := range v.InvalidAD {
		if _, err := nepalidate.FromAD(a[0], a[1], a[2]); !isLibraryError(err) {
			t.Errorf("FromAD(%v) error = %v", a, err)
		}
		if _, _, _, err := nepalidate.ADToBS(a[0], a[1], a[2]); !isLibraryError(err) {
			t.Errorf("ADToBS(%v) error = %v", a, err)
		}
	}
}

func runArith(t *testing.T, name string, list []arithVector, f func(nepalidate.Date, int) (nepalidate.Date, error)) {
	t.Helper()
	for _, a := range list {
		got, err := f(mustParse(t, a.Date), a.N)
		if a.Error {
			if !isLibraryError(err) {
				t.Errorf("%s(%s, %d): got %v, %v; want an error", name, a.Date, a.N, got, err)
			}
			continue
		}
		if err != nil || got.String() != a.Result {
			t.Errorf("%s(%s, %d) = %v, %v; want %s", name, a.Date, a.N, got, err, a.Result)
		}
	}
}

func TestArithmetic(t *testing.T) {
	v := load(t)
	runArith(t, "PlusDays", v.PlusDays, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.PlusDays(n) })
	runArith(t, "MinusDays", v.PlusDays, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.MinusDays(-n) })
	runArith(t, "PlusMonths", v.PlusMonths, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.PlusMonths(n) })
	runArith(t, "MinusMonths", v.PlusMonths, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.MinusMonths(-n) })
	runArith(t, "PlusYears", v.PlusYears, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.PlusYears(n) })
	runArith(t, "MinusYears", v.PlusYears, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.MinusYears(-n) })
	runArith(t, "WithMonth", v.WithMonth, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.WithMonth(n) })
	runArith(t, "WithYear", v.WithYear, func(d nepalidate.Date, n int) (nepalidate.Date, error) { return d.WithYear(n) })

	// Extremes must fail cleanly, without overflow.
	mid := nepalidate.MustNew(2082, 1, 1)
	huge := []int{1 << 30, -(1 << 30), math.MaxInt, math.MinInt}
	steps := map[string]func(int) (nepalidate.Date, error){
		"PlusDays": mid.PlusDays, "MinusDays": mid.MinusDays, "PlusWeeks": mid.PlusWeeks, "MinusWeeks": mid.MinusWeeks,
		"PlusMonths": mid.PlusMonths, "MinusMonths": mid.MinusMonths, "PlusYears": mid.PlusYears, "MinusYears": mid.MinusYears,
	}
	for _, n := range huge {
		for name, f := range steps {
			if _, err := f(n); !errors.Is(err, nepalidate.ErrOutOfRange) {
				t.Errorf("%s(%d) error = %v, want ErrOutOfRange", name, n, err)
			}
		}
	}
	if w, err := mid.PlusWeeks(2); err != nil || w.String() != "2082-01-15" {
		t.Errorf("PlusWeeks(2) = %v, %v", w, err)
	}
	if w, err := mid.MinusWeeks(1); err != nil || w.String() != "2081-12-25" {
		t.Errorf("MinusWeeks(1) = %v, %v", w, err)
	}
	if _, err := mid.WithDay(32); !errors.Is(err, nepalidate.ErrInvalidDate) {
		t.Errorf("WithDay(32) error = %v", err)
	}
	if w, err := mid.WithDay(31); err != nil || w.String() != "2082-01-31" {
		t.Errorf("WithDay(31) = %v, %v", w, err)
	}
	if _, err := mid.WithMonth(13); !errors.Is(err, nepalidate.ErrInvalidDate) {
		t.Errorf("WithMonth(13) error = %v", err)
	}
	if _, err := mid.WithYear(5002); !errors.Is(err, nepalidate.ErrOutOfRange) {
		t.Errorf("WithYear(5002) error = %v", err)
	}
	d := nepalidate.MustNew(2081, 2, 32)
	checks := map[string]nepalidate.Date{
		"2081-02-01": d.FirstDayOfMonth(), "2081-02-32": d.LastDayOfMonth(),
		"2081-01-01": d.FirstDayOfYear(), "2081-12-31": d.LastDayOfYear(),
	}
	for want, got := range checks {
		if got.String() != want {
			t.Errorf("got %s, want %s", got, want)
		}
	}
}

func TestPeriods(t *testing.T) {
	v := load(t)
	for _, p := range v.Period {
		a, b := mustParse(t, p.From), mustParse(t, p.To)
		got := a.PeriodUntil(b)
		res := [6]int{got.Years, got.Months, got.Days, a.DaysUntil(b), a.MonthsUntil(b), a.YearsUntil(b)}
		want := [6]int{p.Years, p.Months, p.Days, p.DaysUntil, p.MonthsUntil, p.YearsUntil}
		if res != want {
			t.Errorf("%s -> %s: %v, want %v", p.From, p.To, res, want)
		}
		if a.Compare(b) != -b.Compare(a) || a.Before(b) != b.After(a) || a.Equal(b) != (a.DaysUntil(b) == 0) {
			t.Errorf("%s vs %s: inconsistent comparison", p.From, p.To)
		}
	}
}

func TestFiscalYear(t *testing.T) {
	v := load(t)
	for _, f := range v.Fiscal {
		if f.FiscalYearStart != nil {
			s, err1 := nepalidate.FiscalYearStart(*f.FiscalYearStart)
			e, err2 := nepalidate.FiscalYearEnd(*f.FiscalYearStart)
			if err1 != nil || err2 != nil || s.String() != f.Start || e.String() != f.End {
				t.Errorf("fiscal year %d: %v %v %v %v; want %s %s", *f.FiscalYearStart, s, err1, e, err2, f.Start, f.End)
			}
			continue
		}
		d := mustParse(t, f.Date)
		if d.FiscalYear() != f.FiscalYear || d.FiscalQuarter() != f.FiscalQuarter ||
			d.FiscalYearLabel(nepalidate.English) != f.LabelEn || d.FiscalYearLabel(nepalidate.Nepali) != f.LabelNe {
			t.Errorf("%s: %d %d %s %s; want %d %d %s %s", f.Date, d.FiscalYear(), d.FiscalQuarter(),
				d.FiscalYearLabel(nepalidate.English), d.FiscalYearLabel(nepalidate.Nepali),
				f.FiscalYear, f.FiscalQuarter, f.LabelEn, f.LabelNe)
		}
	}
	if _, err := nepalidate.FiscalYearEnd(5001); !errors.Is(err, nepalidate.ErrOutOfRange) {
		t.Errorf("FiscalYearEnd(5001) error = %v", err)
	}
}

func TestFormatAndParse(t *testing.T) {
	v := load(t)
	for _, f := range v.Format {
		lang, err := nepalidate.ParseLang(f.Lang)
		if err != nil {
			t.Fatalf("ParseLang(%q): %v", f.Lang, err)
		}
		got, err := mustParse(t, f.Date).Format(f.Pattern, lang)
		if f.Error {
			if !errors.Is(err, nepalidate.ErrInvalidPattern) {
				t.Errorf("Format(%s, %q, %s) = %q, %v; want ErrInvalidPattern", f.Date, f.Pattern, f.Lang, got, err)
			}
			continue
		}
		if err != nil || got != f.Result {
			t.Errorf("Format(%s, %q, %s) = %q, %v; want %q", f.Date, f.Pattern, f.Lang, got, err, f.Result)
		}
	}
	if _, err := nepalidate.MinDate().Format("yyyy", nepalidate.Lang("fr")); !errors.Is(err, nepalidate.ErrInvalidText) {
		t.Errorf("Format with unknown language error = %v", err)
	}
	for _, p := range v.Parse {
		got, err := nepalidate.Parse(p.Text)
		if p.Error {
			if !isLibraryError(err) {
				t.Errorf("Parse(%q) = %v, %v; want an error", p.Text, got, err)
			}
			continue
		}
		if err != nil || got.String() != p.Result {
			t.Errorf("Parse(%q) = %v, %v; want %s", p.Text, got, err, p.Result)
		}
		// Text round trip.
		var back nepalidate.Date
		text, _ := got.MarshalText()
		if err := back.UnmarshalText(text); err != nil || back != got {
			t.Errorf("text round trip of %s = %v, %v", got, back, err)
		}
	}
	if s := nepalidate.ToDevanagari("2082-01-01"); s != "२०८२-०१-०१" {
		t.Errorf("ToDevanagari = %q", s)
	}
	if s := nepalidate.ToASCIIDigits("२०८२-०१-०१"); s != "2082-01-01" {
		t.Errorf("ToASCIIDigits = %q", s)
	}
	var j struct {
		D nepalidate.Date `json:"d"`
	}
	if err := json.Unmarshal([]byte(`{"d":"2082-01-01"}`), &j); err != nil || j.D != nepalidate.MustNew(2082, 1, 1) {
		t.Errorf("JSON decode = %v, %v", j.D, err)
	}
	if out, err := json.Marshal(j); err != nil || string(out) != `{"d":"2082-01-01"}` {
		t.Errorf("JSON encode = %s, %v", out, err)
	}
}

func TestMonthGrid(t *testing.T) {
	v := load(t)
	for _, g := range v.MonthGrid {
		weeks, err := nepalidate.MonthGrid(g.Year, g.Month)
		if err != nil {
			t.Fatalf("MonthGrid(%d, %d): %v", g.Year, g.Month, err)
		}
		if len(weeks) != len(g.Weeks) {
			t.Errorf("MonthGrid(%d, %d): %d weeks, want %d", g.Year, g.Month, len(weeks), len(g.Weeks))
			continue
		}
		for w := range weeks {
			for c := 0; c < 7; c++ {
				day := 0
				if cell := weeks[w][c]; cell != nil {
					day = cell.Day()
					if cell.Year() != g.Year || cell.Month() != g.Month {
						t.Errorf("MonthGrid(%d, %d): cell %s outside the month", g.Year, g.Month, cell)
					}
				}
				if day != g.Weeks[w][c] {
					t.Errorf("MonthGrid(%d, %d) week %d col %d = %d, want %d", g.Year, g.Month, w, c, day, g.Weeks[w][c])
				}
			}
		}
	}
	if _, err := nepalidate.MonthGrid(2082, 13); !errors.Is(err, nepalidate.ErrInvalidDate) {
		t.Errorf("MonthGrid(2082, 13) error = %v", err)
	}
}

func TestToday(t *testing.T) {
	now := time.Now().UTC()
	today := nepalidate.Today()
	// Today is the UTC day or the next one (Nepal is UTC+5:45).
	utc, err := nepalidate.FromTime(now)
	if err != nil {
		t.Fatalf("FromTime(now): %v", err)
	}
	if diff := utc.DaysUntil(today); diff != 0 && diff != 1 {
		t.Errorf("Today() = %s, UTC day = %s", today, utc)
	}
}
