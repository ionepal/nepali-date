{{HEADER}}
-- Conformance test for install.sql (SQL Server). Run in the database where install.sql was run:
--   sqlcmd -S <server> -d <database> -b -i sqlserver_test.sql
-- Cases come from conformance/vectors.json. Raises an error (exit code 1 with -b) if anything differs.
-- AD dates here are DATE values: proleptic Gregorian (see README.md); the JDN checks cover the rest.
SET NOCOUNT ON;

DROP TABLE IF EXISTS #t_conv, #t_year_start, #t_invalid, #t_plus_days, #t_plus_months, #t_plus_years,
    #t_period, #t_fiscal, #t_fiscal_range, #t_names, #t_result;

CREATE TABLE #t_conv (bs_year INT, bs_month INT, bs_day INT, bs_iso VARCHAR(10) COLLATE DATABASE_DEFAULT, ad DATE,
    jdn INT, weekday INT, len_month INT, len_year INT);
CREATE TABLE #t_year_start (bs_year INT, jdn INT);
CREATE TABLE #t_invalid (bs_year INT, bs_month INT, bs_day INT);
CREATE TABLE #t_plus_days (bs_year INT, bs_month INT, bs_day INT, n INT, result VARCHAR(10) COLLATE DATABASE_DEFAULT);
CREATE TABLE #t_plus_months (bs_year INT, bs_month INT, bs_day INT, n INT, result VARCHAR(10) COLLATE DATABASE_DEFAULT);
CREATE TABLE #t_plus_years (bs_year INT, bs_month INT, bs_day INT, n INT, result VARCHAR(10) COLLATE DATABASE_DEFAULT);
CREATE TABLE #t_period (y1 INT, m1 INT, d1 INT, y2 INT, m2 INT, d2 INT, days_until INT);
CREATE TABLE #t_fiscal (bs_year INT, bs_month INT, bs_day INT, fiscal_year INT, fiscal_quarter INT,
    label_en NVARCHAR(20) COLLATE DATABASE_DEFAULT, label_ne NVARCHAR(20) COLLATE DATABASE_DEFAULT);
CREATE TABLE #t_fiscal_range (fiscal_year INT, start_iso VARCHAR(10) COLLATE DATABASE_DEFAULT, end_iso VARCHAR(10) COLLATE DATABASE_DEFAULT);
CREATE TABLE #t_names (kind VARCHAR(7) COLLATE DATABASE_DEFAULT, num INT, lang VARCHAR(2) COLLATE DATABASE_DEFAULT, name NVARCHAR(20) COLLATE DATABASE_DEFAULT);
CREATE TABLE #t_result (check_name VARCHAR(100) NOT NULL, failures INT NOT NULL);

-- @ROWS conv INTO #t_conv
-- @ROWS year_start INTO #t_year_start
-- @ROWS invalid INTO #t_invalid
-- @ROWS plus_days INTO #t_plus_days
-- @ROWS plus_months INTO #t_plus_months
-- @ROWS plus_years INTO #t_plus_years
-- @ROWS period INTO #t_period
-- @ROWS fiscal INTO #t_fiscal
-- @ROWS fiscal_range INTO #t_fiscal_range
-- @ROWS names INTO #t_names

-- NULL-safe "differs": EXISTS (SELECT a EXCEPT SELECT b). Text is compared as bytes (VARBINARY), so that
-- case-insensitive or legacy collations cannot hide a difference.

-- the table itself
INSERT INTO #t_result SELECT 'table: row count', CASE WHEN COUNT(*) = {{ROW_COUNT}} THEN 0 ELSE 1 END FROM dbo.ionepal_bs_month;
INSERT INTO #t_result SELECT 'table: first and last day', CASE WHEN MIN(start_jdn) = {{MIN_JDN}} AND MAX(start_jdn + days - 1) = {{MAX_JDN}} THEN 0 ELSE 1 END FROM dbo.ionepal_bs_month;
INSERT INTO #t_result SELECT 'table: months follow each other', COUNT(*) FROM (
    SELECT start_jdn, LAG(start_jdn + days) OVER (ORDER BY bs_year, bs_month) AS expected,
           bs_year * 12 + bs_month - LAG(bs_year * 12 + bs_month) OVER (ORDER BY bs_year, bs_month) AS step
    FROM dbo.ionepal_bs_month) AS x
    WHERE x.expected IS NOT NULL AND (x.start_jdn <> x.expected OR x.step <> 1);
INSERT INTO #t_result SELECT 'version row', CASE WHEN COUNT(*) = 1 THEN 0 ELSE 1 END FROM dbo.ionepal_version
    WHERE data_version = '{{DATA_VERSION}}' AND first_year = {{FIRST_YEAR}} AND last_year = {{LAST_YEAR}}
      AND calendar_rule = '{{CALENDAR_RULE}}';
INSERT INTO #t_result SELECT 'version table has one row', CASE WHEN COUNT(*) = 1 THEN 0 ELSE 1 END FROM dbo.ionepal_version;

-- year starts (whole table)
INSERT INTO #t_result SELECT 'year start: bs_to_jdn', COUNT(*) FROM #t_year_start
    WHERE EXISTS (SELECT dbo.ionepal_bs_to_jdn(bs_year, 1, 1) EXCEPT SELECT jdn);

-- conversions
INSERT INTO #t_result SELECT 'conv: bs_to_jdn', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT dbo.ionepal_bs_to_jdn(bs_year, bs_month, bs_day) EXCEPT SELECT jdn);
INSERT INTO #t_result SELECT 'conv: jdn_to_bs_iso', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT CAST(dbo.ionepal_jdn_to_bs_iso(jdn) AS VARBINARY(20)) EXCEPT SELECT CAST(bs_iso AS VARBINARY(20)));
INSERT INTO #t_result SELECT 'conv: bs_to_ad', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT dbo.ionepal_bs_to_ad(bs_year, bs_month, bs_day) EXCEPT SELECT ad);
INSERT INTO #t_result SELECT 'conv: ad_to_bs_iso', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT CAST(dbo.ionepal_ad_to_bs_iso(ad) AS VARBINARY(20)) EXCEPT SELECT CAST(bs_iso AS VARBINARY(20)));
INSERT INTO #t_result SELECT 'conv: ad_to_bs (table function)', COUNT(*) FROM #t_conv AS c
    OUTER APPLY dbo.ionepal_ad_to_bs(c.ad) AS r
    WHERE EXISTS (SELECT r.bs_year, r.bs_month, r.bs_day EXCEPT SELECT c.bs_year, c.bs_month, c.bs_day);
INSERT INTO #t_result SELECT 'conv: ad_to_jdn', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT dbo.ionepal_ad_to_jdn(ad) EXCEPT SELECT jdn);
INSERT INTO #t_result SELECT 'conv: jdn_to_ad', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT dbo.ionepal_jdn_to_ad(jdn) EXCEPT SELECT ad);
INSERT INTO #t_result SELECT 'conv: weekday', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT dbo.ionepal_bs_weekday(bs_year, bs_month, bs_day) EXCEPT SELECT weekday);
INSERT INTO #t_result SELECT 'conv: days_in_month', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT dbo.ionepal_bs_days_in_month(bs_year, bs_month) EXCEPT SELECT len_month);
INSERT INTO #t_result SELECT 'conv: days_in_year', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT dbo.ionepal_bs_days_in_year(bs_year) EXCEPT SELECT len_year);
INSERT INTO #t_result SELECT 'conv: is_valid', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_is_valid(bs_year, bs_month, bs_day) AS INT) EXCEPT SELECT 1);
INSERT INTO #t_result SELECT 'conv: format_iso', COUNT(*) FROM #t_conv WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_format_iso(bs_year, bs_month, bs_day) AS VARBINARY(20)) EXCEPT SELECT CAST(bs_iso AS VARBINARY(20)));

-- invalid dates give 0 / NULL
INSERT INTO #t_result SELECT 'invalid: is_valid', COUNT(*) FROM #t_invalid WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_is_valid(bs_year, bs_month, bs_day) AS INT) EXCEPT SELECT 0);
INSERT INTO #t_result SELECT 'invalid: NULL results', COUNT(*) FROM #t_invalid
    WHERE dbo.ionepal_bs_to_jdn(bs_year, bs_month, bs_day) IS NOT NULL OR dbo.ionepal_bs_to_ad(bs_year, bs_month, bs_day) IS NOT NULL
       OR dbo.ionepal_bs_format_iso(bs_year, bs_month, bs_day) IS NOT NULL OR dbo.ionepal_bs_add_days(bs_year, bs_month, bs_day, 0) IS NOT NULL
       OR dbo.ionepal_bs_add_months(bs_year, bs_month, bs_day, 0) IS NOT NULL OR dbo.ionepal_bs_weekday(bs_year, bs_month, bs_day) IS NOT NULL;

-- arithmetic (expected NULL = outside the table)
INSERT INTO #t_result SELECT 'add_days', COUNT(*) FROM #t_plus_days WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_add_days(bs_year, bs_month, bs_day, n) AS VARBINARY(20)) EXCEPT SELECT CAST(result AS VARBINARY(20)));
INSERT INTO #t_result SELECT 'add_months', COUNT(*) FROM #t_plus_months WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_add_months(bs_year, bs_month, bs_day, n) AS VARBINARY(20)) EXCEPT SELECT CAST(result AS VARBINARY(20)));
INSERT INTO #t_result SELECT 'add_years', COUNT(*) FROM #t_plus_years WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_add_years(bs_year, bs_month, bs_day, n) AS VARBINARY(20)) EXCEPT SELECT CAST(result AS VARBINARY(20)));
INSERT INTO #t_result SELECT 'days_between', COUNT(*) FROM #t_period WHERE EXISTS (SELECT dbo.ionepal_bs_days_between(y1, m1, d1, y2, m2, d2) EXCEPT SELECT days_until);

-- fiscal year
INSERT INTO #t_result SELECT 'fiscal: year and quarter', COUNT(*) FROM #t_fiscal
    WHERE EXISTS (SELECT dbo.ionepal_bs_fiscal_year(bs_year, bs_month), dbo.ionepal_bs_fiscal_quarter(bs_year, bs_month) EXCEPT SELECT fiscal_year, fiscal_quarter);
INSERT INTO #t_result SELECT 'fiscal: labels', COUNT(*) FROM #t_fiscal
    WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_fiscal_year_label(bs_year, bs_month, N'en') AS VARBINARY(100)), CAST(dbo.ionepal_bs_fiscal_year_label(bs_year, bs_month, N'ne') AS VARBINARY(100)),
                         CAST(dbo.ionepal_bs_fiscal_year_label(bs_year, bs_month, N'hi') AS VARBINARY(100))
                  EXCEPT SELECT CAST(label_en AS VARBINARY(100)), CAST(label_ne AS VARBINARY(100)), CAST(label_ne AS VARBINARY(100)));
INSERT INTO #t_result SELECT 'fiscal: start and end', COUNT(*) FROM #t_fiscal_range
    WHERE EXISTS (SELECT CAST(dbo.ionepal_bs_fiscal_year_start(fiscal_year) AS VARBINARY(20)), CAST(dbo.ionepal_bs_fiscal_year_end(fiscal_year) AS VARBINARY(20))
                  EXCEPT SELECT CAST(start_iso AS VARBINARY(20)), CAST(end_iso AS VARBINARY(20)));

-- names
INSERT INTO #t_result SELECT 'names', COUNT(*) FROM #t_names
    WHERE EXISTS (SELECT CAST(CASE kind WHEN 'month' THEN dbo.ionepal_bs_month_name(num, lang) ELSE dbo.ionepal_weekday_name(num, lang) END AS VARBINARY(100))
                  EXCEPT SELECT CAST(name AS VARBINARY(100)));

-- single cases: got, expected (NULL = expect NULL)
INSERT INTO #t_result SELECT 'single: ' + x.what, CASE WHEN EXISTS (SELECT CAST(x.got AS VARBINARY(200)) EXCEPT SELECT CAST(x.expected AS VARBINARY(200))) THEN 1 ELSE 0 END
FROM (VALUES
    ('jdn_to_bs_iso(min)', CAST(dbo.ionepal_jdn_to_bs_iso({{MIN_JDN}}) AS NVARCHAR(40)), CAST('{{MIN_ISO}}' AS NVARCHAR(40))),
    ('jdn_to_bs_iso(max)', dbo.ionepal_jdn_to_bs_iso({{MAX_JDN}}), '{{MAX_ISO}}'),
    ('jdn_to_bs_iso(min - 1)', dbo.ionepal_jdn_to_bs_iso({{MIN_JDN}} - 1), NULL),
    ('jdn_to_bs_iso(max + 1)', dbo.ionepal_jdn_to_bs_iso({{MAX_JDN}} + 1), NULL),
    ('ad_to_bs_iso(2025-04-14)', dbo.ionepal_ad_to_bs_iso(CAST('2025-04-14' AS DATE)), '2082-01-01'),
    ('bs_to_ad(2082-01-01)', CONVERT(NVARCHAR(40), dbo.ionepal_bs_to_ad(2082, 1, 1), 23), '2025-04-14'),
    ('weekday(2082-01-01)', CAST(dbo.ionepal_bs_weekday(2082, 1, 1) AS NVARCHAR(40)), '1'),
    ('ad_to_bs_iso(NULL)', dbo.ionepal_ad_to_bs_iso(NULL), NULL),
    ('jdn_to_ad(0)', CONVERT(NVARCHAR(40), dbo.ionepal_jdn_to_ad(0), 23), NULL),
    ('is_valid(NULL, 1, 1)', CAST(CAST(dbo.ionepal_bs_is_valid(NULL, 1, 1) AS INT) AS NVARCHAR(40)), '0'),
    ('add_days(n NULL)', dbo.ionepal_bs_add_days(2082, 1, 1, NULL), NULL),
    ('add_days(+2147483647)', dbo.ionepal_bs_add_days(2082, 1, 1, 2147483647), NULL),
    ('add_days(-2147483648)', dbo.ionepal_bs_add_days(2082, 1, 1, -2147483647 - 1), NULL),
    ('add_months(+2147483647)', dbo.ionepal_bs_add_months(2082, 1, 1, 2147483647), NULL),
    ('add_months(-2147483648)', dbo.ionepal_bs_add_months(2082, 1, 1, -2147483647 - 1), NULL),
    ('add_months(32 Jestha, 1) clamps', dbo.ionepal_bs_add_months({{CLAMP_YEAR}}, 2, 32, 1), '{{CLAMP_EXPECTED}}'),
    ('add_years(huge)', dbo.ionepal_bs_add_years(2082, 1, 1, 2147483647), NULL),
    ('days_between(invalid)', CAST(dbo.ionepal_bs_days_between(2082, 1, 1, 2082, 13, 1) AS NVARCHAR(40)), NULL),
    ('fiscal_year(2082, 4)', CAST(dbo.ionepal_bs_fiscal_year(2082, 4) AS NVARCHAR(40)), '2082'),
    ('fiscal_year(2083, 3)', CAST(dbo.ionepal_bs_fiscal_year(2083, 3) AS NVARCHAR(40)), '2082'),
    ('fiscal_year(2082, 13)', CAST(dbo.ionepal_bs_fiscal_year(2082, 13) AS NVARCHAR(40)), NULL),
    ('fiscal_year_label(xx)', dbo.ionepal_bs_fiscal_year_label(2082, 4, N'xx'), NULL),
    ('fiscal_year_end(last year)', dbo.ionepal_bs_fiscal_year_end({{LAST_YEAR}}), NULL),
    ('month_name(13)', dbo.ionepal_bs_month_name(13, N'en'), NULL),
    ('month_name(0)', dbo.ionepal_bs_month_name(0, N'en'), NULL),
    ('month_name(xx)', dbo.ionepal_bs_month_name(1, N'xx'), NULL),
    ('month_name(EN)', dbo.ionepal_bs_month_name(1, N'EN'), N'Baisakh'),
    ('weekday_name(7)', dbo.ionepal_weekday_name(7, N'en'), NULL),
    ('to_devanagari', dbo.ionepal_to_devanagari(N'2082/83 x9'), {{u:२०८२/८३ x९}}),
    ('days_in_month(2082, 13)', CAST(dbo.ionepal_bs_days_in_month(2082, 13) AS NVARCHAR(40)), NULL),
    ('today is valid', CASE WHEN dbo.ionepal_today_bs_iso() LIKE '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN N'ok' END, N'ok')
) AS x (what, got, expected);

SELECT check_name, failures FROM #t_result WHERE failures > 0 ORDER BY check_name;

DECLARE @checks INT = (SELECT COUNT(*) FROM #t_result);
DECLARE @failures INT = (SELECT SUM(failures) FROM #t_result);
DECLARE @failed_checks INT = (SELECT COUNT(*) FROM #t_result WHERE failures > 0);
IF @failures > 0
BEGIN
    DECLARE @msg NVARCHAR(400) = CONCAT(N'ionepal Nepali Date: ', @failed_checks, N' of ', @checks, N' checks FAILED (', @failures, N' mismatches)');
    THROW 50000, @msg, 1;
END;
PRINT CONCAT('ionepal Nepali Date (SQL Server): all passed (', @checks, ' checks)');
