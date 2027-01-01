#pragma once

#include <QDate>
#include <QString>

/**
 * @brief 农历日期、节日、干支与生肖计算（1900-01-31 至 2100-12-31）。
 *
 * 农历数据采用 1900–2100 年通用农历月大小 / 闰月表（与香港天文台历表一致），
 * 不依赖第三方库，供日历单元格、插入农历日期与模板宏使用。
 */
class DiaryLunar {
public:
    /** @brief 农历日期结构。 */
    struct Date {
        int year = 0;       ///< 农历年（以春节为界）
        int month = 0;      ///< 农历月 1–12
        int day = 0;        ///< 农历日 1–30
        bool leap = false;  ///< 是否为闰月
    };

    /** @brief 公历日期是否在支持范围内（1900-01-31 至 2100-12-31）。 */
    static bool isSupported(const QDate& date);
    /** @brief 公历转农历；超出范围返回 year=0 的空结构。 */
    static Date fromSolar(const QDate& date);
    /** @brief 农历转公历；无效农历日期返回无效 QDate。 */
    static QDate toSolar(int lunarYear, int lunarMonth, int lunarDay, bool leap = false);

    /** @brief 农历日中文名（初一…初十、十一…十九、二十、廿一…廿九、三十）。 */
    static QString dayName(int lunarDay);
    /** @brief 农历月中文名（正月、二月…冬月、腊月，闰月带「闰」前缀）。 */
    static QString monthName(int lunarMonth, bool leap = false);
    /** @brief 农历完整日期文本，例如「腊月十二」或「闰六月初一」。 */
    static QString dateText(const QDate& date);
    /** @brief 日历单元格用短文本：优先农历节日，其次公历节日，否则农历日名。 */
    static QString shortDayText(const QDate& date);
    /** @brief 节日名称（农历节日优先，其次公历节日；无则空）。 */
    static QString festival(const QDate& date);
    /** @brief 干支纪年，例如「丙午」。 */
    static QString ganzhiYear(int lunarYear);
    /** @brief 生肖，例如「马」。 */
    static QString zodiac(int lunarYear);
    /** @brief 完整农历描述，例如「农历丙午年腊月十二」。 */
    static QString fullText(const QDate& date);
    /** @brief 从出生日期到今天已经走过的整月数（负值表示尚未出生）。 */
    static int ageMonths(const QDate& birthDate, const QDate& today = QDate::currentDate());
};
