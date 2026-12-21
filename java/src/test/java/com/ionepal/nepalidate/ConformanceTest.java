// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidate;

import java.io.ByteArrayOutputStream;
import java.io.FileInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;

/**
 * Runs the shared conformance vectors (libraries/conformance/vectors.json) that every ionepal library must
 * pass. Plain Java, no test framework: prints the counts and exits with 1 on any failure.
 *
 * <p>Usage: {@code java -cp <classes> com.ionepal.nepalidate.ConformanceTest [path/to/vectors.json]}
 * (default {@code ../conformance/vectors.json}, relative to the java folder).
 */
public final class ConformanceTest {
    private static int checks;
    private static int failures;
    private static int sectionChecks;
    private static int sectionFailures;

    private interface Op { NepaliDate apply(NepaliDate d, int n); }
    private interface Thrower { void run(); }

    public static void main(String[] args) throws IOException {
        String path = args.length > 0 ? args[0] : "../conformance/vectors.json";
        Map<String, Object> v = obj(MiniJson.parse(readUtf8(path)));
        System.out.println("ionepal Nepali Date (Java) conformance, vectors " + v.get("version") + ", " + path);

        section("data and names");
        eq(BsCalendar.DATA_VERSION, v.get("version"), "DATA_VERSION");
        eq(BsCalendar.FIRST_YEAR, num(v.get("firstYear")), "FIRST_YEAR");
        eq(BsCalendar.LAST_YEAR, num(v.get("lastYear")), "LAST_YEAR");
        if (v.containsKey("rule")) eq(BsCalendar.CALENDAR_RULE, v.get("rule"), "CALENDAR_RULE");
        else eq(BsCalendar.CALENDAR_RULE, "Surya-Dhruva 1.0", "CALENDAR_RULE");
        // publishedFirst / publishedLast / source, if still in the vectors, are no longer part of the API: ignored
        eq(NepaliDate.MIN.toString(), v.get("min"), "MIN");
        eq(NepaliDate.MAX.toString(), v.get("max"), "MAX");
        Map<String, Object> names = obj(v.get("names"));
        for (String lang : new String[] {"en", "ne", "hi"}) {
            eq(Arrays.asList(BsCalendar.monthNames(lang)), obj(names.get("months")).get(lang), "months " + lang);
            eq(Arrays.asList(BsCalendar.weekdayNames(lang)), obj(names.get("weekdays")).get(lang), "weekdays " + lang);
            eq(Arrays.asList(BsCalendar.weekdayShortNames(lang)), obj(names.get("weekdaysShort")).get(lang), "weekdaysShort " + lang);
        }
        eq(obj(names.get("months")).keySet().size(), 3, "month name languages");
        endSection();

        section("every year start");
        List<Object> starts = list(v.get("yearStartJdn"));
        int firstYear = num(v.get("firstYear"));
        for (int i = 0; i < starts.size(); i++) {
            final int y = firstYear + i;
            if (i < starts.size() - 1) {
                Integer got = call(new Getter<Integer>() { public Integer get() { return NepaliDate.of(y, 1, 1).toJdn(); } });
                eq(got, num(starts.get(i)), "year start " + y);
            } else {
                eq(NepaliDate.MAX.toJdn() + 1, num(starts.get(i)), "end of last year");
            }
        }
        endSection();

        section("conversions");
        for (Object o : list(v.get("conversions"))) {
            final Map<String, Object> c = obj(o);
            final String bs = (String) c.get("bs"), ad = (String) c.get("ad");
            try {
                NepaliDate d = NepaliDate.parse(bs);
                String[] p = ad.split("-");
                eq(d.toJdn(), num(c.get("jdn")), "toJdn " + bs);
                eq(d.toAd().toString(), ad, "toAd " + bs);
                eq(BsCalendar.bsToAd(d.getYear(), d.getMonth(), d.getDay()).toString(), ad, "bsToAd " + bs);
                eq(NepaliDate.fromAd(Integer.parseInt(p[0]), Integer.parseInt(p[1]), Integer.parseInt(p[2])).toString(), bs, "fromAd " + ad);
                eq(BsCalendar.adToBs(Integer.parseInt(p[0]), Integer.parseInt(p[1]), Integer.parseInt(p[2])).toString(), bs, "adToBs " + ad);
                eq(NepaliDate.fromJdn(num(c.get("jdn"))).toString(), bs, "fromJdn " + bs);
                eq(NepaliDate.fromEpochDay(d.toEpochDay()), d, "epoch day " + bs);
                eq(Arrays.asList((Object) d.getWeekday(), d.getDayOfYear(), d.lengthOfMonth(), d.lengthOfYear()),
                        Arrays.asList((Object) num(c.get("weekday")), num(c.get("dayOfYear")), num(c.get("lengthOfMonth")),
                                num(c.get("lengthOfYear"))), "fields " + bs);
            } catch (RuntimeException e) {
                fail("conversion " + bs + ": " + e);
            }
        }
        for (Object o : list(v.get("invalidBs"))) {
            List<Object> t = list(o);
            final int y = num(t.get(0)), m = num(t.get(1)), d = num(t.get(2));
            eq(NepaliDate.isValid(y, m, d), false, "isValid " + t);
            eq(BsCalendar.isValidBs(y, m, d), false, "isValidBs " + t);
            fails(new Thrower() { public void run() { NepaliDate.of(y, m, d); } }, "of " + t);
        }
        for (Object o : list(v.get("invalidAd"))) {
            List<Object> t = list(o);
            final int y = num(t.get(0)), m = num(t.get(1)), d = num(t.get(2));
            fails(new Thrower() { public void run() { NepaliDate.fromAd(y, m, d); } }, "fromAd " + t);
        }
        endSection();

        section("arithmetic");
        run(v, "plusDays", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.plusDays(n); } });
        run(v, "plusMonths", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.plusMonths(n); } });
        run(v, "plusYears", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.plusYears(n); } });
        run(v, "withMonth", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.withMonth(n); } });
        run(v, "withYear", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.withYear(n); } });
        // the minus forms are the plus forms with -n
        run(v, "plusDays", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.minusDays(-n); } });
        run(v, "plusMonths", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.minusMonths(-n); } });
        run(v, "plusYears", new Op() { public NepaliDate apply(NepaliDate d, int n) { return d.minusYears(-n); } });
        endSection();

        section("periods");
        for (Object o : list(v.get("period"))) {
            Map<String, Object> p = obj(o);
            try {
                NepaliDate a = NepaliDate.parse((String) p.get("from")), b = NepaliDate.parse((String) p.get("to"));
                NepaliPeriod per = a.periodUntil(b);
                eq(Arrays.asList(per.getYears(), per.getMonths(), per.getDays(), a.daysUntil(b), a.monthsUntil(b), a.yearsUntil(b)),
                        Arrays.asList(num(p.get("years")), num(p.get("months")), num(p.get("days")), num(p.get("daysUntil")),
                                num(p.get("monthsUntil")), num(p.get("yearsUntil"))), "period " + p);
            } catch (RuntimeException e) {
                fail("period " + p + ": " + e);
            }
        }
        endSection();

        section("fiscal year");
        for (Object o : list(v.get("fiscal"))) {
            Map<String, Object> f = obj(o);
            try {
                if (f.containsKey("fiscalYearStart")) {
                    int fy = num(f.get("fiscalYearStart"));
                    eq(NepaliDate.fiscalYearStart(fy).toString(), f.get("start"), "fiscalYearStart " + fy);
                    eq(NepaliDate.fiscalYearEnd(fy).toString(), f.get("end"), "fiscalYearEnd " + fy);
                    continue;
                }
                NepaliDate d = NepaliDate.parse((String) f.get("date"));
                eq(Arrays.asList((Object) d.getFiscalYear(), d.getFiscalQuarter(), d.fiscalYearLabel("en"), d.fiscalYearLabel("ne")),
                        Arrays.asList((Object) num(f.get("fiscalYear")), num(f.get("fiscalQuarter")), f.get("labelEn"), f.get("labelNe")),
                        "fiscal " + f);
                eq(d.fiscalYearLabel(), f.get("labelEn"), "fiscalYearLabel() " + f);
            } catch (RuntimeException e) {
                fail("fiscal " + f + ": " + e);
            }
        }
        endSection();

        section("format and parse");
        for (Object o : list(v.get("format"))) {
            final Map<String, Object> f = obj(o);
            final String date = (String) f.get("date"), pattern = (String) f.get("pattern"), lang = (String) f.get("lang");
            if (Boolean.TRUE.equals(f.get("error"))) {
                fails(new Thrower() { public void run() { NepaliDate.parse(date).format(pattern, lang); } }, "format " + f);
            } else {
                String got = call(new Getter<String>() { public String get() { return NepaliDate.parse(date).format(pattern, lang); } });
                eq(got, f.get("result"), "format " + f);
            }
        }
        for (Object o : list(v.get("parse"))) {
            final Map<String, Object> f = obj(o);
            final String text = (String) f.get("text");
            if (Boolean.TRUE.equals(f.get("error"))) {
                fails(new Thrower() { public void run() { NepaliDate.parse(text); } }, "parse " + f);
            } else {
                String got = call(new Getter<String>() { public String get() { return NepaliDate.parse(text).toString(); } });
                eq(got, f.get("result"), "parse " + f);
            }
        }
        endSection();

        section("month grid");
        for (Object o : list(v.get("monthGrid"))) {
            Map<String, Object> g = obj(o);
            final int y = num(g.get("year")), m = num(g.get("month"));
            try {
                List<List<Long>> got = new ArrayList<List<Long>>();
                for (List<NepaliDate> week : NepaliDate.monthGrid(y, m)) {
                    List<Long> w = new ArrayList<Long>();
                    for (NepaliDate c : week) w.add(c == null ? 0L : (long) c.getDay());
                    got.add(w);
                }
                eq(got, g.get("weeks"), "monthGrid " + y + "-" + m);
            } catch (RuntimeException e) {
                fail("monthGrid " + y + "-" + m + ": " + e);
            }
        }
        endSection();

        System.out.println((failures == 0 ? "PASS" : "FAIL") + ": " + (checks - failures) + "/" + checks + " checks passed, "
                + failures + " failed");
        if (failures > 0) System.exit(1);
    }

    // ------------------------------------------------------------------ helpers

    private interface Getter<T> { T get(); }

    private static void run(Map<String, Object> v, String key, Op op) {
        for (Object o : list(v.get(key))) {
            final Map<String, Object> t = obj(o);
            try {
                final NepaliDate d = NepaliDate.parse((String) t.get("date"));
                final int n = num(t.get("n"));
                final Op f = op;
                if (Boolean.TRUE.equals(t.get("error"))) {
                    fails(new Thrower() { public void run() { f.apply(d, n); } }, key + " " + t);
                } else {
                    eq(op.apply(d, n).toString(), t.get("result"), key + " " + t);
                }
            } catch (RuntimeException e) {
                fail(key + " " + t + ": " + e);
            }
        }
    }

    private static <T> T call(Getter<T> g) {
        try {
            return g.get();
        } catch (RuntimeException e) {
            return null; // reported by the following eq() as a mismatch
        }
    }

    private static void section(String name) {
        sectionChecks = checks;
        sectionFailures = failures;
        System.out.print("  " + name + ": ");
    }

    private static void endSection() {
        int c = checks - sectionChecks, f = failures - sectionFailures;
        System.out.println((c - f) + "/" + c + (f == 0 ? " ok" : " (" + f + " FAILED)"));
    }

    private static void eq(Object got, Object want, String what) {
        checks++;
        boolean ok = got == null ? want == null : (normal(got).equals(normal(want)));
        if (!ok) record(what + ": got " + got + ", want " + want);
    }

    /** Whole numbers compare as Long so Integer results match JSON numbers. */
    private static Object normal(Object o) {
        if (o instanceof Integer) return Long.valueOf((Integer) o);
        if (o instanceof List) {
            List<Object> out = new ArrayList<Object>();
            for (Object x : (List<?>) o) out.add(normal(x));
            return out;
        }
        return o;
    }

    private static void fails(Thrower t, String what) {
        checks++;
        try {
            t.run();
            record(what + ": expected NepaliDateException, nothing thrown");
        } catch (NepaliDateException e) {
            // expected
        } catch (RuntimeException e) {
            record(what + ": expected NepaliDateException, got " + e);
        }
    }

    private static void fail(String message) {
        checks++;
        record(message);
    }

    private static void record(String message) {
        failures++;
        if (failures <= 50) System.out.println("\n    FAIL " + message);
    }

    @SuppressWarnings("unchecked")
    private static Map<String, Object> obj(Object o) { return (Map<String, Object>) o; }

    @SuppressWarnings("unchecked")
    private static List<Object> list(Object o) { return (List<Object>) o; }

    private static int num(Object o) { return (int) (long) (Long) o; }

    private static String readUtf8(String path) throws IOException {
        InputStream in = new FileInputStream(path);
        try {
            ByteArrayOutputStream b = new ByteArrayOutputStream();
            byte[] buf = new byte[65536];
            for (int n; (n = in.read(buf)) > 0; ) b.write(buf, 0, n);
            return new String(b.toByteArray(), "UTF-8");
        } finally {
            in.close();
        }
    }
}
