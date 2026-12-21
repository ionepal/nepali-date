{{HEADER}}
-- Conformance test for install.sql (PostgreSQL). Run in the database where install.sql was run:
--   psql -v ON_ERROR_STOP=1 -d <database> -f postgresql_test.sql
-- Cases come from conformance/vectors.json. Raises an exception (psql exit code 3) if anything differs.
-- AD dates here are date values: proleptic Gregorian (see README.md); the JDN checks cover the rest.
\set ON_ERROR_STOP on
SET client_min_messages = warning;

CREATE TEMP TABLE t_conv (bs_year int, bs_month int, bs_day int, bs_iso text, ad date, jdn int, weekday int,
    len_month int, len_year int);
CREATE TEMP TABLE t_year_start (bs_year int, jdn int);
CREATE TEMP TABLE t_invalid (bs_year int, bs_month int, bs_day int);
CREATE TEMP TABLE t_plus_days (bs_year int, bs_month int, bs_day int, n int, result text);
CREATE TEMP TABLE t_plus_months (bs_year int, bs_month int, bs_day int, n int, result text);
CREATE TEMP TABLE t_plus_years (bs_year int, bs_month int, bs_day int, n int, result text);
CREATE TEMP TABLE t_period (y1 int, m1 int, d1 int, y2 int, m2 int, d2 int, days_until int);
CREATE TEMP TABLE t_fiscal (bs_year int, bs_month int, bs_day int, fiscal_year int, fiscal_quarter int, label_en text, label_ne text);
CREATE TEMP TABLE t_fiscal_range (fiscal_year int, start_iso text, end_iso text);
CREATE TEMP TABLE t_names (kind text, num int, lang text, name text);
CREATE TEMP TABLE t_result (check_name text NOT NULL, failures bigint NOT NULL);

-- @ROWS conv INTO t_conv
-- @ROWS year_start INTO t_year_start
-- @ROWS invalid INTO t_invalid
-- @ROWS plus_days INTO t_plus_days
-- @ROWS plus_months INTO t_plus_months
-- @ROWS plus_years INTO t_plus_years
-- @ROWS period INTO t_period
-- @ROWS fiscal INTO t_fiscal
-- @ROWS fiscal_range INTO t_fiscal_range
-- @ROWS names INTO t_names

-- the table itself
INSERT INTO t_result SELECT 'table: row count', CASE WHEN count(*) = {{ROW_COUNT}} THEN 0 ELSE 1 END FROM public.ionepal_bs_month;
INSERT INTO t_result SELECT 'table: first and last day', CASE WHEN min(start_jdn) = {{MIN_JDN}} AND max(start_jdn + days - 1) = {{MAX_JDN}} THEN 0 ELSE 1 END FROM public.ionepal_bs_month;
INSERT INTO t_result SELECT 'table: months follow each other', count(*) FROM (
    SELECT start_jdn, lag(start_jdn + days) OVER w AS expected, bs_year * 12 + bs_month - lag(bs_year * 12 + bs_month) OVER w AS step
    FROM public.ionepal_bs_month WINDOW w AS (ORDER BY bs_year, bs_month)) x
    WHERE x.expected IS NOT NULL AND (x.start_jdn <> x.expected OR x.step <> 1);
INSERT INTO t_result SELECT 'version row', CASE WHEN count(*) = 1 THEN 0 ELSE 1 END FROM public.ionepal_version
    WHERE data_version = '{{DATA_VERSION}}' AND first_year = {{FIRST_YEAR}} AND last_year = {{LAST_YEAR}}
      AND calendar_rule = '{{CALENDAR_RULE}}';
INSERT INTO t_result SELECT 'version table has one row', CASE WHEN count(*) = 1 THEN 0 ELSE 1 END FROM public.ionepal_version;

-- year starts (whole table)
INSERT INTO t_result SELECT 'year start: bs_to_jdn', count(*) FROM t_year_start WHERE public.ionepal_bs_to_jdn(bs_year, 1, 1) IS DISTINCT FROM jdn;

-- conversions
INSERT INTO t_result SELECT 'conv: bs_to_jdn', count(*) FROM t_conv WHERE public.ionepal_bs_to_jdn(bs_year, bs_month, bs_day) IS DISTINCT FROM jdn;
INSERT INTO t_result SELECT 'conv: jdn_to_bs_iso', count(*) FROM t_conv WHERE public.ionepal_jdn_to_bs_iso(jdn) IS DISTINCT FROM bs_iso;
INSERT INTO t_result SELECT 'conv: bs_to_ad', count(*) FROM t_conv WHERE public.ionepal_bs_to_ad(bs_year, bs_month, bs_day) IS DISTINCT FROM ad;
INSERT INTO t_result SELECT 'conv: ad_to_bs_iso', count(*) FROM t_conv WHERE public.ionepal_ad_to_bs_iso(ad) IS DISTINCT FROM bs_iso;
INSERT INTO t_result SELECT 'conv: ad_to_bs (table function)', count(*) FROM t_conv c
    LEFT JOIN LATERAL public.ionepal_ad_to_bs(c.ad) r ON true
    WHERE (r.bs_year, r.bs_month, r.bs_day) IS DISTINCT FROM (c.bs_year, c.bs_month, c.bs_day);
INSERT INTO t_result SELECT 'conv: ad_to_jdn', count(*) FROM t_conv WHERE public.ionepal_ad_to_jdn(ad) IS DISTINCT FROM jdn;
INSERT INTO t_result SELECT 'conv: jdn_to_ad', count(*) FROM t_conv WHERE public.ionepal_jdn_to_ad(jdn) IS DISTINCT FROM ad;
INSERT INTO t_result SELECT 'conv: weekday', count(*) FROM t_conv WHERE public.ionepal_bs_weekday(bs_year, bs_month, bs_day) IS DISTINCT FROM weekday;
INSERT INTO t_result SELECT 'conv: days_in_month', count(*) FROM t_conv WHERE public.ionepal_bs_days_in_month(bs_year, bs_month) IS DISTINCT FROM len_month;
INSERT INTO t_result SELECT 'conv: days_in_year', count(*) FROM t_conv WHERE public.ionepal_bs_days_in_year(bs_year) IS DISTINCT FROM len_year;
INSERT INTO t_result SELECT 'conv: is_valid', count(*) FROM t_conv WHERE public.ionepal_bs_is_valid(bs_year, bs_month, bs_day) IS DISTINCT FROM true;
INSERT INTO t_result SELECT 'conv: format_iso', count(*) FROM t_conv WHERE public.ionepal_bs_format_iso(bs_year, bs_month, bs_day) IS DISTINCT FROM bs_iso;

-- invalid dates give false / NULL
INSERT INTO t_result SELECT 'invalid: is_valid', count(*) FROM t_invalid WHERE public.ionepal_bs_is_valid(bs_year, bs_month, bs_day) IS DISTINCT FROM false;
INSERT INTO t_result SELECT 'invalid: NULL results', count(*) FROM t_invalid
    WHERE public.ionepal_bs_to_jdn(bs_year, bs_month, bs_day) IS NOT NULL OR public.ionepal_bs_to_ad(bs_year, bs_month, bs_day) IS NOT NULL
       OR public.ionepal_bs_format_iso(bs_year, bs_month, bs_day) IS NOT NULL OR public.ionepal_bs_add_days(bs_year, bs_month, bs_day, 0) IS NOT NULL
       OR public.ionepal_bs_add_months(bs_year, bs_month, bs_day, 0) IS NOT NULL OR public.ionepal_bs_weekday(bs_year, bs_month, bs_day) IS NOT NULL;

-- arithmetic (expected NULL = outside the table)
INSERT INTO t_result SELECT 'add_days', count(*) FROM t_plus_days WHERE public.ionepal_bs_add_days(bs_year, bs_month, bs_day, n) IS DISTINCT FROM result;
INSERT INTO t_result SELECT 'add_months', count(*) FROM t_plus_months WHERE public.ionepal_bs_add_months(bs_year, bs_month, bs_day, n) IS DISTINCT FROM result;
INSERT INTO t_result SELECT 'add_years', count(*) FROM t_plus_years WHERE public.ionepal_bs_add_years(bs_year, bs_month, bs_day, n) IS DISTINCT FROM result;
INSERT INTO t_result SELECT 'days_between', count(*) FROM t_period WHERE public.ionepal_bs_days_between(y1, m1, d1, y2, m2, d2) IS DISTINCT FROM days_until;

-- fiscal year
INSERT INTO t_result SELECT 'fiscal: year and quarter', count(*) FROM t_fiscal
    WHERE (public.ionepal_bs_fiscal_year(bs_year, bs_month), public.ionepal_bs_fiscal_quarter(bs_year, bs_month)) IS DISTINCT FROM (fiscal_year, fiscal_quarter);
INSERT INTO t_result SELECT 'fiscal: labels', count(*) FROM t_fiscal
    WHERE (public.ionepal_bs_fiscal_year_label(bs_year, bs_month, 'en'), public.ionepal_bs_fiscal_year_label(bs_year, bs_month, 'ne'),
           public.ionepal_bs_fiscal_year_label(bs_year, bs_month, 'hi')) IS DISTINCT FROM (label_en, label_ne, label_ne);
INSERT INTO t_result SELECT 'fiscal: start and end', count(*) FROM t_fiscal_range
    WHERE (public.ionepal_bs_fiscal_year_start(fiscal_year), public.ionepal_bs_fiscal_year_end(fiscal_year)) IS DISTINCT FROM (start_iso, end_iso);

-- names
INSERT INTO t_result SELECT 'names', count(*) FROM t_names
    WHERE CASE kind WHEN 'month' THEN public.ionepal_bs_month_name(num, lang) ELSE public.ionepal_weekday_name(num, lang) END IS DISTINCT FROM name;

-- single cases: got, expected (NULL = expect NULL)
INSERT INTO t_result SELECT 'single: ' || x.what, CASE WHEN x.got IS DISTINCT FROM x.expected THEN 1 ELSE 0 END
FROM (VALUES
    ('jdn_to_bs_iso(min)', public.ionepal_jdn_to_bs_iso({{MIN_JDN}}), '{{MIN_ISO}}'::text),
    ('jdn_to_bs_iso(max)', public.ionepal_jdn_to_bs_iso({{MAX_JDN}}), '{{MAX_ISO}}'),
    ('jdn_to_bs_iso(min - 1)', public.ionepal_jdn_to_bs_iso({{MIN_JDN}} - 1), NULL),
    ('jdn_to_bs_iso(max + 1)', public.ionepal_jdn_to_bs_iso({{MAX_JDN}} + 1), NULL),
    ('ad_to_bs_iso(2025-04-14)', public.ionepal_ad_to_bs_iso(DATE '2025-04-14'), '2082-01-01'),
    ('bs_to_ad(2082-01-01)', to_char(public.ionepal_bs_to_ad(2082, 1, 1), 'YYYY-MM-DD'), '2025-04-14'),
    ('weekday(2082-01-01)', public.ionepal_bs_weekday(2082, 1, 1)::text, '1'),
    ('ad_to_bs_iso(NULL)', public.ionepal_ad_to_bs_iso(NULL), NULL),
    ('jdn_to_ad(0)', public.ionepal_jdn_to_ad(0)::text, NULL),
    ('is_valid(NULL, 1, 1)', public.ionepal_bs_is_valid(NULL, 1, 1)::text, 'false'),
    ('add_days(n NULL)', public.ionepal_bs_add_days(2082, 1, 1, NULL), NULL),
    ('add_days(+2147483647)', public.ionepal_bs_add_days(2082, 1, 1, 2147483647), NULL),
    ('add_days(-2147483648)', public.ionepal_bs_add_days(2082, 1, 1, -2147483647 - 1), NULL),
    ('add_months(+2147483647)', public.ionepal_bs_add_months(2082, 1, 1, 2147483647), NULL),
    ('add_months(-2147483648)', public.ionepal_bs_add_months(2082, 1, 1, -2147483647 - 1), NULL),
    ('add_months(32 Jestha, 1) clamps', public.ionepal_bs_add_months({{CLAMP_YEAR}}, 2, 32, 1), '{{CLAMP_EXPECTED}}'),
    ('add_years(huge)', public.ionepal_bs_add_years(2082, 1, 1, 2147483647), NULL),
    ('days_between(invalid)', public.ionepal_bs_days_between(2082, 1, 1, 2082, 13, 1)::text, NULL),
    ('fiscal_year(2082, 4)', public.ionepal_bs_fiscal_year(2082, 4)::text, '2082'),
    ('fiscal_year(2083, 3)', public.ionepal_bs_fiscal_year(2083, 3)::text, '2082'),
    ('fiscal_year(2082, 13)', public.ionepal_bs_fiscal_year(2082, 13)::text, NULL),
    ('fiscal_year_label(xx)', public.ionepal_bs_fiscal_year_label(2082, 4, 'xx'), NULL),
    ('fiscal_year_end(last year)', public.ionepal_bs_fiscal_year_end({{LAST_YEAR}}), NULL),
    ('month_name(13)', public.ionepal_bs_month_name(13, 'en'), NULL),
    ('month_name(0)', public.ionepal_bs_month_name(0, 'en'), NULL),
    ('month_name(xx)', public.ionepal_bs_month_name(1, 'xx'), NULL),
    ('month_name(EN)', public.ionepal_bs_month_name(1, 'EN'), 'Baisakh'),
    ('weekday_name(7)', public.ionepal_weekday_name(7, 'en'), NULL),
    ('to_devanagari', public.ionepal_to_devanagari('2082/83 x9'), {{u:२०८२/८३ x९}}),
    ('days_in_month(2082, 13)', public.ionepal_bs_days_in_month(2082, 13)::text, NULL),
    ('today is valid', CASE WHEN public.ionepal_today_bs_iso() ~ '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' THEN 'ok' END, 'ok')
) AS x (what, got, expected);

SELECT check_name, failures FROM t_result WHERE failures > 0 ORDER BY check_name;
SET client_min_messages = notice;

DO $$
DECLARE
    v_checks bigint;
    v_failed bigint;
    v_failures bigint;
BEGIN
    SELECT count(*), count(*) FILTER (WHERE failures > 0), coalesce(sum(failures), 0)
      INTO v_checks, v_failed, v_failures FROM t_result;
    IF v_failures > 0 THEN
        RAISE EXCEPTION 'ionepal Nepali Date: % of % checks FAILED (% mismatches)', v_failed, v_checks, v_failures;
    END IF;
    RAISE NOTICE 'ionepal Nepali Date (PostgreSQL): all passed (% checks)', v_checks;
END
$$;
