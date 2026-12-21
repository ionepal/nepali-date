// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Examples. They are run by "go test" and their output is checked.

package nepalidate_test

import (
	"encoding/json"
	"errors"
	"fmt"
	"strings"

	nepalidate "github.com/ionepal/nepali-date/go"
)

func Example() {
	d, err := nepalidate.New(2082, 1, 1)
	if err != nil {
		panic(err)
	}
	fmt.Println(d)
	fmt.Println(d.AD())
	fmt.Println(d.Weekday())
	s, err := d.Format("d MMMM yyyy, EEEE", nepalidate.Nepali)
	if err != nil {
		panic(err)
	}
	fmt.Println(s)
	// Output:
	// 2082-01-01
	// 2025 4 14
	// Monday
	// १ वैशाख २०८२, सोमबार
}

func ExampleNew() {
	d, err := nepalidate.New(2081, 2, 32)
	fmt.Println(d, err)

	_, err = nepalidate.New(2082, 1, 32) // Baisakh 2082 has 31 days
	fmt.Println(errors.Is(err, nepalidate.ErrInvalidDate))

	_, err = nepalidate.New(5002, 1, 1)
	fmt.Println(errors.Is(err, nepalidate.ErrOutOfRange))
	fmt.Println(err)
	// Output:
	// 2081-02-32 <nil>
	// true
	// true
	// nepalidate: date outside BS 1000-5001: BS year 5002 (must be 1000-5001)
}

func ExampleFromAD() {
	d, err := nepalidate.FromAD(2025, 4, 14)
	if err != nil {
		panic(err)
	}
	fmt.Println(d)

	y, m, day, err := nepalidate.BSToAD(2082, 1, 1)
	fmt.Println(y, m, day, err)
	// Output:
	// 2082-01-01
	// 2025 4 14 <nil>
}

func ExampleParse() {
	d, err := nepalidate.Parse("२०८२/१/१")
	fmt.Println(d, err)

	_, err = nepalidate.Parse("2082-01-32")
	fmt.Println(errors.Is(err, nepalidate.ErrInvalidDate))

	_, err = nepalidate.Parse("01-01-2082")
	fmt.Println(errors.Is(err, nepalidate.ErrInvalidText))
	// Output:
	// 2082-01-01 <nil>
	// true
	// true
}

func ExampleDate_PlusMonths() {
	d := nepalidate.MustNew(2081, 2, 32) // 32 Jestha
	next, err := d.PlusMonths(1)         // Asar 2081 has 31 days
	fmt.Println(next, err)

	later, err := d.PlusDays(100)
	fmt.Println(later, err)
	// Output:
	// 2081-03-31 <nil>
	// 2081-06-06 <nil>
}

func ExampleDate_PeriodUntil() {
	birth := nepalidate.MustNew(2050, 5, 15)
	day := nepalidate.MustNew(2082, 1, 10)
	fmt.Printf("%+v\n", birth.PeriodUntil(day))
	fmt.Println(birth.YearsUntil(day), birth.DaysUntil(day))
	// Output:
	// {Years:31 Months:7 Days:26}
	// 31 11558
}

func ExampleDate_FiscalYear() {
	d := nepalidate.MustNew(2082, 1, 1)
	fmt.Println(d.FiscalYear(), d.FiscalQuarter(), d.FiscalYearLabel(nepalidate.English), d.FiscalYearLabel(nepalidate.Nepali))

	start, _ := nepalidate.FiscalYearStart(2082)
	end, _ := nepalidate.FiscalYearEnd(2082)
	fmt.Println(start, end)
	// Output:
	// 2081 4 2081/82 २०८१/८२
	// 2082-04-01 2083-03-32
}

func ExampleDate_Format() {
	d := nepalidate.MustNew(2082, 1, 1)
	for _, c := range []struct {
		pattern string
		lang    nepalidate.Lang
	}{
		{"EEE dd/MM/yy", nepalidate.English},
		{"yyyy MMMM d", nepalidate.Hindi},
		{"d 'o''clock'", nepalidate.English},
	} {
		s, err := d.Format(c.pattern, c.lang)
		fmt.Println(s, err)
	}
	_, err := d.Format("hh:mm", nepalidate.English)
	fmt.Println(errors.Is(err, nepalidate.ErrInvalidPattern))
	// Output:
	// Mon 01/01/82 <nil>
	// २०८२ वैशाख १ <nil>
	// 1 o'clock <nil>
	// true
}

func ExampleMonthGrid() {
	weeks, err := nepalidate.MonthGrid(2082, 1)
	if err != nil {
		panic(err)
	}
	for _, week := range weeks {
		cells := make([]string, 7)
		for i, cell := range week {
			if cell == nil {
				cells[i] = "--"
			} else {
				cells[i] = fmt.Sprintf("%02d", cell.Day())
			}
		}
		fmt.Println(strings.Join(cells, " "))
	}
	// Output:
	// -- 01 02 03 04 05 06
	// 07 08 09 10 11 12 13
	// 14 15 16 17 18 19 20
	// 21 22 23 24 25 26 27
	// 28 29 30 31 -- -- --
}

func ExampleDate_MarshalText() {
	var v struct {
		Date nepalidate.Date `json:"date"`
	}
	if err := json.Unmarshal([]byte(`{"date":"2082-01-01"}`), &v); err != nil {
		panic(err)
	}
	next, _ := v.Date.PlusDays(1)
	out, _ := json.Marshal(map[string]nepalidate.Date{"next": next})
	fmt.Println(string(out))
	// Output:
	// {"next":"2082-01-02"}
}

func ExampleToday() {
	today := nepalidate.Today()
	fmt.Println(today.Format("EEEE, d MMMM yyyy", nepalidate.English))
}
