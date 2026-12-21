{{HEADER}}
-- Conformance test for install.sql (MySQL). Run in the database where install.sql was run:
--   mysql -u <user> -p <database> < mysql_test.sql
-- Cases come from conformance/vectors.json. Fails with SQLSTATE 45000 (mysql exit code 1) if anything differs.
-- AD dates here are DATE values: proleptic Gregorian (see README.md); dates before 1000-01-01 (outside MySQL's
-- DATE range) are left out of the AD checks (ad is NULL); the JDN checks cover them.
-- Text is compared as bytes (CAST AS BINARY); <=> is MySQL's NULL-safe equality.
SET NAMES utf8mb4;

DROP TEMPORARY TABLE IF EXISTS t_conv, t_year_start, t_invalid, t_plus_days, t_plus_months, t_plus_years,
    t_period, t_fiscal, t_fiscal_range, t_names, t_result;

CREATE TEMPORARY TABLE t_conv (bs_year INT, bs_month INT, bs_day INT, bs_iso VARCHAR(10), ad DATE NULL, jdn INT, weekday INT,
    len_month INT, len_year INT) DEFAULT CHARSET = utf8mb4;
CREATE TEMPORARY TABLE t_year_start (bs_year INT, jdn INT);
CREATE TEMPORARY TABLE t_invalid (bs_year INT, bs_month INT, bs_day INT);
CREATE TEMPORARY TABLE t_plus_days (bs_year INT, bs_month INT, bs_day INT, n INT, result VARCHAR(10)) DEFAULT CHARSET = utf8mb4;
CREATE TEMPORARY TABLE t_plus_months (bs_year INT, bs_month INT, bs_day INT, n INT, result VARCHAR(10)) DEFAULT CHARSET = utf8mb4;
CREATE TEMPORARY TABLE t_plus_years (bs_year INT, bs_month INT, bs_day INT, n INT, result VARCHAR(10)) DEFAULT CHARSET = utf8mb4;
CREATE TEMPORARY TABLE t_period (y1 INT, m1 INT, d1 INT, y2 INT, m2 INT, d2 INT, days_until INT);
CREATE TEMPORARY TABLE t_fiscal (bs_year INT, bs_month INT, bs_day INT, fiscal_year INT, fiscal_quarter INT,
    label_en VARCHAR(20), label_ne VARCHAR(20)) DEFAULT CHARSET = utf8mb4;
CREATE TEMPORARY TABLE t_fiscal_range (fiscal_year INT, start_iso VARCHAR(10), end_iso VARCHAR(10)) DEFAULT CHARSET = utf8mb4;
CREATE TEMPORARY TABLE t_names (kind VARCHAR(7), num INT, lang VARCHAR(2), name VARCHAR(20)) DEFAULT CHARSET = utf8mb4;
CREATE TEMPORARY TABLE t_result (check_name VARCHAR(100) NOT NULL, failures INT NOT NULL) DEFAULT CHARSET = utf8mb4;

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
INSERT INTO t_result SELECT 'table: row count', CASE WHEN COUNT(*) = {{ROW_COUNT}} THEN 0 ELSE 1 END FROM ionepal_bs_month;
INSERT INTO t_result SELECT 'table: first and last day', CASE WHEN MIN(start_jdn) = {{MIN_JDN}} AND MAX(start_jdn + days - 1) = {{MAX_JDN}} THEN 0 ELSE 1 END FROM ionepal_bs_month;
INSERT INTO t_result SELECT 'table: months follow each other', COUNT(*) FROM (
    SELECT start_jdn, LAG(start_jdn + days) OVER w AS expected, bs_year * 12 + bs_month - LAG(bs_year * 12 + bs_month) OVER w AS step
    FROM ionepal_bs_month WINDOW w AS (ORDER BY bs_year, bs_month)) AS x
    WHERE x.expected IS NOT NULL AND (x.start_jdn <> x.expected OR x.step <> 1);
INSERT INTO t_result SELECT 'version row', CASE WHEN COUNT(*) = 1 THEN 0 ELSE 1 END FROM ionepal_version
    WHERE data_version = '{{DATA_VERSION}}' AND first_year = {{FIRST_YEAR}} AND last_year = {{LAST_YEAR}}
      AND calendar_rule = '{{CALENDAR_RULE}}';
INSERT INTO t_result SELECT 'version table has one row', CASE WHEN COUNT(*) = 1 THEN 0 ELSE 1 END FROM ionepal_version;

-- year starts (whole table)
INSERT INTO t_result SELECT 'year start: bs_to_jdn', COUNT(*) FROM t_year_start WHERE NOT (ionepal_bs_to_jdn(bs_year, 1, 1) <=> jdn);

-- conversions
INSERT INTO t_result SELECT 'conv: bs_to_jdn', COUNT(*) FROM t_conv WHERE NOT (ionepal_bs_to_jdn(bs_year, bs_month, bs_day) <=> jdn);
INSERT INTO t_result SELECT 'conv: jdn_to_bs_iso', COUNT(*) FROM t_conv WHERE NOT (CAST(ionepal_jdn_to_bs_iso(jdn) AS BINARY) <=> CAST(bs_iso AS BINARY));
INSERT INTO t_result SELECT 'conv: bs_to_ad', COUNT(*) FROM t_conv WHERE ad IS NOT NULL AND NOT (ionepal_bs_to_ad(bs_year, bs_month, bs_day) <=> ad);
INSERT INTO t_result SELECT 'conv: ad_to_bs_iso', COUNT(*) FROM t_conv WHERE ad IS NOT NULL AND NOT (CAST(ionepal_ad_to_bs_iso(ad) AS BINARY) <=> CAST(bs_iso AS BINARY));
INSERT INTO t_result SELECT 'conv: ad_to_jdn', COUNT(*) FROM t_conv WHERE ad IS NOT NULL AND NOT (ionepal_ad_to_jdn(ad) <=> jdn);
INSERT INTO t_result SELECT 'conv: jdn_to_ad', COUNT(*) FROM t_conv WHERE ad IS NOT NULL AND NOT (ionepal_jdn_to_ad(jdn) <=> ad);
INSERT INTO t_result SELECT 'conv: AD dates checked', CASE WHEN COUNT(*) >= 100 THEN 0 ELSE 1 END FROM t_conv WHERE ad IS NOT NULL;
INSERT INTO t_result SELECT 'conv: weekday', COUNT(*) FROM t_conv WHERE NOT (ionepal_bs_weekday(bs_year, bs_month, bs_day) <=> weekday);
INSERT INTO t_result SELECT 'conv: days_in_month', COUNT(*) FROM t_conv WHERE NOT (ionepal_bs_days_in_month(bs_year, bs_month) <=> len_month);
INSERT INTO t_result SELECT 'conv: days_in_year', COUNT(*) FROM t_conv WHERE NOT (ionepal_bs_days_in_year(bs_year) <=> len_year);
INSERT INTO t_result SELECT 'conv: is_valid', COUNT(*) FROM t_conv WHERE NOT (ionepal_bs_is_valid(bs_year, bs_month, bs_day) <=> 1);
INSERT INTO t_result SELECT 'conv: format_iso', COUNT(*) FROM t_conv WHERE NOT (CAST(ionepal_bs_format_iso(bs_year, bs_month, bs_day) AS BINARY) <=> CAST(bs_iso AS BINARY));

-- invalid dates give 0 / NULL
INSERT INTO t_result SELECT 'invalid: is_valid', COUNT(*) FROM t_invalid WHERE NOT (ionepal_bs_is_valid(bs_year, bs_month, bs_day) <=> 0);
INSERT INTO t_result SELECT 'invalid: NULL results', COUNT(*) FROM t_invalid
    WHERE ionepal_bs_to_jdn(bs_year, bs_month, bs_day) IS NOT NULL OR ionepal_bs_to_ad(bs_year, bs_month, bs_day) IS NOT NULL
       OR ionepal_bs_format_iso(bs_year, bs_month, bs_day) IS NOT NULL OR ionepal_bs_add_days(bs_year, bs_month, bs_day, 0) IS NOT NULL
       OR ionepal_bs_add_months(bs_year, bs_month, bs_day, 0) IS NOT NULL OR ionepal_bs_weekday(bs_year, bs_month, bs_day) IS NOT NULL;

-- arithmetic (expected NULL = outside the table)
INSERT INTO t_result SELECT 'add_days', COUNT(*) FROM t_plus_days WHERE NOT (CAST(ionepal_bs_add_days(bs_year, bs_month, bs_day, n) AS BINARY) <=> CAST(result AS BINARY));
INSERT INTO t_result SELECT 'add_months', COUNT(*) FROM t_plus_months WHERE NOT (CAST(ionepal_bs_add_months(bs_year, bs_month, bs_day, n) AS BINARY) <=> CAST(result AS BINARY));
INSERT INTO t_result SELECT 'add_years', COUNT(*) FROM t_plus_years WHERE NOT (CAST(ionepal_bs_add_years(bs_year, bs_month, bs_day, n) AS BINARY) <=> CAST(result AS BINARY));
INSERT INTO t_result SELECT 'days_between', COUNT(*) FROM t_period WHERE NOT (ionepal_bs_days_between(y1, m1, d1, y2, m2, d2) <=> days_until);

-- fiscal year
INSERT INTO t_result SELECT 'fiscal: year and quarter', COUNT(*) FROM t_fiscal
    WHERE NOT (ionepal_bs_fiscal_year(bs_year, bs_month) <=> fiscal_year AND ionepal_bs_fiscal_quarter(bs_year, bs_month) <=> fiscal_quarter);
INSERT INTO t_result SELECT 'fiscal: labels', COUNT(*) FROM t_fiscal
    WHERE NOT (CAST(ionepal_bs_fiscal_year_label(bs_year, bs_month, 'en') AS BINARY) <=> CAST(label_en AS BINARY)
           AND CAST(ionepal_bs_fiscal_year_label(bs_year, bs_month, 'ne') AS BINARY) <=> CAST(label_ne AS BINARY)
           AND CAST(ionepal_bs_fiscal_year_label(bs_year, bs_month, 'hi') AS BINARY) <=> CAST(label_ne AS BINARY));
INSERT INTO t_result SELECT 'fiscal: start and end', COUNT(*) FROM t_fiscal_range
    WHERE NOT (CAST(ionepal_bs_fiscal_year_start(fiscal_year) AS BINARY) <=> CAST(start_iso AS BINARY)
           AND CAST(ionepal_bs_fiscal_year_end(fiscal_year) AS BINARY) <=> CAST(end_iso AS BINARY));

-- names
INSERT INTO t_result SELECT 'names', COUNT(*) FROM t_names
    WHERE NOT (CAST(CASE kind WHEN 'month' THEN ionepal_bs_month_name(num, lang) ELSE ionepal_weekday_name(num, lang) END AS BINARY) <=> CAST(name AS BINARY));

-- single cases: got, expected (NULL = expect NULL)
INSERT INTO t_result SELECT CONCAT('single: ', x.what), CASE WHEN CAST(x.got AS BINARY) <=> CAST(x.expected AS BINARY) THEN 0 ELSE 1 END
FROM (
              SELECT 'jdn_to_bs_iso(min)' AS what, ionepal_jdn_to_bs_iso({{MIN_JDN}}) AS got, '{{MIN_ISO}}' AS expected
    UNION ALL SELECT 'jdn_to_bs_iso(max)', ionepal_jdn_to_bs_iso({{MAX_JDN}}), '{{MAX_ISO}}'
    UNION ALL SELECT 'jdn_to_bs_iso(min - 1)', ionepal_jdn_to_bs_iso({{MIN_JDN}} - 1), NULL
    UNION ALL SELECT 'jdn_to_bs_iso(max + 1)', ionepal_jdn_to_bs_iso({{MAX_JDN}} + 1), NULL
    UNION ALL SELECT 'ad_to_bs_iso(2025-04-14)', ionepal_ad_to_bs_iso(DATE '2025-04-14'), '2082-01-01'
    UNION ALL SELECT 'bs_to_ad(2082-01-01)', DATE_FORMAT(ionepal_bs_to_ad(2082, 1, 1), '%Y-%m-%d'), '2025-04-14'
    UNION ALL SELECT 'weekday(2082-01-01)', CAST(ionepal_bs_weekday(2082, 1, 1) AS CHAR), '1'
    UNION ALL SELECT 'ad_to_bs_iso(NULL)', ionepal_ad_to_bs_iso(NULL), NULL
    UNION ALL SELECT 'ad_to_bs_iso(1000-01-01)', ionepal_ad_to_bs_iso(DATE '1000-01-01'), '{{MYSQL_FIRST_BS}}'
    UNION ALL SELECT 'jdn_to_ad(0)', DATE_FORMAT(ionepal_jdn_to_ad(0), '%Y-%m-%d'), NULL
    UNION ALL SELECT 'is_valid(NULL, 1, 1)', CAST(ionepal_bs_is_valid(NULL, 1, 1) AS CHAR), '0'
    UNION ALL SELECT 'add_days(n NULL)', ionepal_bs_add_days(2082, 1, 1, NULL), NULL
    UNION ALL SELECT 'add_days(+2147483647)', ionepal_bs_add_days(2082, 1, 1, 2147483647), NULL
    UNION ALL SELECT 'add_days(-2147483648)', ionepal_bs_add_days(2082, 1, 1, -2147483648), NULL
    UNION ALL SELECT 'add_months(+2147483647)', ionepal_bs_add_months(2082, 1, 1, 2147483647), NULL
    UNION ALL SELECT 'add_months(-2147483648)', ionepal_bs_add_months(2082, 1, 1, -2147483648), NULL
    UNION ALL SELECT 'add_months(32 Jestha, 1) clamps', ionepal_bs_add_months({{CLAMP_YEAR}}, 2, 32, 1), '{{CLAMP_EXPECTED}}'
    UNION ALL SELECT 'add_years(huge)', ionepal_bs_add_years(2082, 1, 1, 2147483647), NULL
    UNION ALL SELECT 'days_between(invalid)', CAST(ionepal_bs_days_between(2082, 1, 1, 2082, 13, 1) AS CHAR), NULL
    UNION ALL SELECT 'fiscal_year(2082, 4)', CAST(ionepal_bs_fiscal_year(2082, 4) AS CHAR), '2082'
    UNION ALL SELECT 'fiscal_year(2083, 3)', CAST(ionepal_bs_fiscal_year(2083, 3) AS CHAR), '2082'
    UNION ALL SELECT 'fiscal_year(2082, 13)', CAST(ionepal_bs_fiscal_year(2082, 13) AS CHAR), NULL
    UNION ALL SELECT 'fiscal_year_label(xx)', ionepal_bs_fiscal_year_label(2082, 4, 'xx'), NULL
    UNION ALL SELECT 'fiscal_year_end(last year)', ionepal_bs_fiscal_year_end({{LAST_YEAR}}), NULL
    UNION ALL SELECT 'month_name(13)', ionepal_bs_month_name(13, 'en'), NULL
    UNION ALL SELECT 'month_name(0)', ionepal_bs_month_name(0, 'en'), NULL
    UNION ALL SELECT 'month_name(xx)', ionepal_bs_month_name(1, 'xx'), NULL
    UNION ALL SELECT 'month_name(EN)', ionepal_bs_month_name(1, 'EN'), 'Baisakh'
    UNION ALL SELECT 'weekday_name(7)', ionepal_weekday_name(7, 'en'), NULL
    UNION ALL SELECT 'to_devanagari', ionepal_to_devanagari('2082/83 x9'), {{u:२०८२/८३ x९}}
    UNION ALL SELECT 'days_in_month(2082, 13)', CAST(ionepal_bs_days_in_month(2082, 13) AS CHAR), NULL
    UNION ALL SELECT 'today is valid', CASE WHEN ionepal_today_bs_iso() REGEXP '^[0-9]{4}-[0-9]{2}-[0-9]{2}$' THEN 'ok' END, 'ok'
) AS x;

SELECT check_name, failures FROM t_result WHERE failures > 0 ORDER BY check_name;

DROP PROCEDURE IF EXISTS ionepal_test_finish;
DELIMITER $$
CREATE PROCEDURE ionepal_test_finish()
BEGIN
    DECLARE v_checks INT;
    DECLARE v_failed INT;
    DECLARE v_failures INT;
    DECLARE v_msg VARCHAR(200);
    SELECT COUNT(*), SUM(failures > 0), COALESCE(SUM(failures), 0) INTO v_checks, v_failed, v_failures FROM t_result;
    IF v_failures > 0 THEN
        SET v_msg = CONCAT('ionepal Nepali Date: ', v_failed, ' of ', v_checks, ' checks FAILED (', v_failures, ' mismatches)');
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_msg;
    END IF;
    SELECT CONCAT('ionepal Nepali Date (MySQL): all passed (', v_checks, ' checks)') AS result;
END$$
DELIMITER ;
CALL ionepal_test_finish();
DROP PROCEDURE IF EXISTS ionepal_test_finish;
