#include "DiaryLunar.h"

#include <QStringList>

namespace {

// 1900–2100 农历年数据表：低 4 位为闰月月份（0 表示无闰月），
// bit 16 为闰月大小（1=30 天，0=29 天），bit 15..4 为 1–12 月大小（1=30 天，0=29 天）。
static const int kLunarInfo[201] = {
    0x04bd8, 0x04ae0, 0x0a570, 0x054d5, 0x0d260, 0x0d950, 0x16554, 0x056a0, 0x09ad0, 0x055d2,
    0x04ae0, 0x0a5b6, 0x0a4d0, 0x0d250, 0x1d255, 0x0b540, 0x0d6a0, 0x0ada2, 0x095b0, 0x14977,
    0x04970, 0x0a4b0, 0x0b4b5, 0x06a50, 0x06d40, 0x1ab54, 0x02b60, 0x09570, 0x052f2, 0x04970,
    0x06566, 0x0d4a0, 0x0ea50, 0x16a95, 0x05ad0, 0x02b60, 0x186e3, 0x092e0, 0x1c8d7, 0x0c950,
    0x0d4a0, 0x1d8a6, 0x0b550, 0x056a0, 0x1a5b4, 0x025d0, 0x092d0, 0x0d2b2, 0x0a950, 0x0b557,
    0x06ca0, 0x0b550, 0x15355, 0x04da0, 0x0a5b0, 0x14573, 0x052b0, 0x0a9a8, 0x0e950, 0x06aa0,
    0x0aea6, 0x0ab50, 0x04b60, 0x0aae4, 0x0a570, 0x05260, 0x0f263, 0x0d950, 0x05b57, 0x056a0,
    0x096d0, 0x04dd5, 0x04ad0, 0x0a4d0, 0x0d4d4, 0x0d250, 0x0d558, 0x0b540, 0x0b6a0, 0x195a6,
    0x095b0, 0x049b0, 0x0a974, 0x0a4b0, 0x0b27a, 0x06a50, 0x06d40, 0x0af46, 0x0ab60, 0x09570,
    0x04af5, 0x04970, 0x064b0, 0x074a3, 0x0ea50, 0x06b58, 0x05ac0, 0x0ab60, 0x096d5, 0x092e0,
    0x0c960, 0x0d954, 0x0d4a0, 0x0da50, 0x07552, 0x056a0, 0x0abb7, 0x025d0, 0x092d0, 0x0cab5,
    0x0a950, 0x0b4a0, 0x0baa4, 0x0ad50, 0x055d9, 0x04ba0, 0x0a5b0, 0x15176, 0x052b0, 0x0a930,
    0x07954, 0x06aa0, 0x0ad50, 0x05b52, 0x04b60, 0x0a6e6, 0x0a4e0, 0x0d260, 0x0ea65, 0x0d530,
    0x05aa0, 0x076a3, 0x096d0, 0x04afb, 0x04ad0, 0x0a4d0, 0x1d0b6, 0x0d250, 0x0d520, 0x0dd45,
    0x0b5a0, 0x056d0, 0x055b2, 0x049b0, 0x0a577, 0x0a4b0, 0x0aa50, 0x1b255, 0x06d20, 0x0ada0,
    0x14b63, 0x09370, 0x049f8, 0x04970, 0x064b0, 0x168a6, 0x0ea50, 0x06b20, 0x1a6c4, 0x0aae0,
    0x092e0, 0x0d2e3, 0x0c960, 0x0d557, 0x0d4a0, 0x0da50, 0x05d55, 0x056a0, 0x0a6d0, 0x055d4,
    0x052d0, 0x0a9b8, 0x0a950, 0x0b4a0, 0x0b6a6, 0x0ad50, 0x055a0, 0x0aba4, 0x0a5b0, 0x052b0,
    0x0b273, 0x06930, 0x07337, 0x06aa0, 0x0ad50, 0x14b55, 0x04b60, 0x0a570, 0x054e4, 0x0d160,
    0x0e968, 0x0d520, 0x0daa0, 0x16aa6, 0x056d0, 0x04ae0, 0x0a9d4, 0x0a2d0, 0x0d150, 0x0f252,
    0x0d520,

};

const QDate& baseDate() {
    static const QDate base(1900, 1, 31);
    return base;
}

int leapMonth(int year) {
    if (year < 1900 || year > 2100) return 0;
    return kLunarInfo[year - 1900] & 0x0f;
}

int leapDays(int year) {
    if (leapMonth(year) == 0) return 0;
    return (kLunarInfo[year - 1900] & 0x10000) ? 30 : 29;
}

int monthDays(int year, int month) {
    if (year < 1900 || year > 2100 || month < 1 || month > 12) return 29;
    return (kLunarInfo[year - 1900] & (0x10000 >> month)) ? 30 : 29;
}

int yearDays(int year) {
    if (year < 1900 || year > 2100) return 0;
    int total = 348;
    const int info = kLunarInfo[year - 1900];
    for (int bit = 0x8000; bit > 0x8; bit >>= 1) {
        if (info & bit) ++total;
    }
    return total + leapDays(year);
}

QString lunarFestival(const DiaryLunar::Date& lunar) {
    if (lunar.leap) return QString();
    if (lunar.month == 12 && lunar.day == monthDays(lunar.year, 12)) return QStringLiteral("除夕");
    if (lunar.month == 1 && lunar.day == 1) return QStringLiteral("春节");
    if (lunar.month == 1 && lunar.day == 15) return QStringLiteral("元宵节");
    if (lunar.month == 2 && lunar.day == 2) return QStringLiteral("龙抬头");
    if (lunar.month == 5 && lunar.day == 5) return QStringLiteral("端午节");
    if (lunar.month == 7 && lunar.day == 7) return QStringLiteral("七夕节");
    if (lunar.month == 7 && lunar.day == 15) return QStringLiteral("中元节");
    if (lunar.month == 8 && lunar.day == 15) return QStringLiteral("中秋节");
    if (lunar.month == 9 && lunar.day == 9) return QStringLiteral("重阳节");
    if (lunar.month == 10 && lunar.day == 1) return QStringLiteral("寒衣节");
    if (lunar.month == 10 && lunar.day == 15) return QStringLiteral("下元节");
    if (lunar.month == 12 && lunar.day == 8) return QStringLiteral("腊八节");
    if (lunar.month == 12 && lunar.day == 23) return QStringLiteral("小年");
    return QString();
}

QString solarFestival(const QDate& date) {
    if (!date.isValid()) return QString();
    if (date.month() == 1 && date.day() == 1) return QStringLiteral("元旦");
    if (date.month() == 2 && date.day() == 14) return QStringLiteral("情人节");
    if (date.month() == 3 && date.day() == 8) return QStringLiteral("妇女节");
    if (date.month() == 3 && date.day() == 12) return QStringLiteral("植树节");
    if (date.month() == 4 && date.day() == 1) return QStringLiteral("愚人节");
    if (date.month() == 5 && date.day() == 1) return QStringLiteral("劳动节");
    if (date.month() == 5 && date.day() == 4) return QStringLiteral("青年节");
    if (date.month() == 6 && date.day() == 1) return QStringLiteral("儿童节");
    if (date.month() == 7 && date.day() == 1) return QStringLiteral("建党节");
    if (date.month() == 8 && date.day() == 1) return QStringLiteral("建军节");
    if (date.month() == 9 && date.day() == 10) return QStringLiteral("教师节");
    if (date.month() == 10 && date.day() == 1) return QStringLiteral("国庆节");
    if (date.month() == 12 && date.day() == 24) return QStringLiteral("平安夜");
    if (date.month() == 12 && date.day() == 25) return QStringLiteral("圣诞节");
    return QString();
}

const QStringList& heavenlyStems() {
    static const QStringList list = {QStringLiteral("甲"), QStringLiteral("乙"), QStringLiteral("丙"),
                                     QStringLiteral("丁"), QStringLiteral("戊"), QStringLiteral("己"),
                                     QStringLiteral("庚"), QStringLiteral("辛"), QStringLiteral("壬"),
                                     QStringLiteral("癸")};
    return list;
}

const QStringList& earthlyBranches() {
    static const QStringList list = {QStringLiteral("子"), QStringLiteral("丑"), QStringLiteral("寅"),
                                     QStringLiteral("卯"), QStringLiteral("辰"), QStringLiteral("巳"),
                                     QStringLiteral("午"), QStringLiteral("未"), QStringLiteral("申"),
                                     QStringLiteral("酉"), QStringLiteral("戌"), QStringLiteral("亥")};
    return list;
}

const QStringList& animals() {
    static const QStringList list = {QStringLiteral("鼠"), QStringLiteral("牛"), QStringLiteral("虎"),
                                     QStringLiteral("兔"), QStringLiteral("龙"), QStringLiteral("蛇"),
                                     QStringLiteral("马"), QStringLiteral("羊"), QStringLiteral("猴"),
                                     QStringLiteral("鸡"), QStringLiteral("狗"), QStringLiteral("猪")};
    return list;
}

} // namespace

bool DiaryLunar::isSupported(const QDate& date) {
    if (!date.isValid()) return false;
    const QDate end(2100, 12, 31);
    return date >= baseDate() && date <= end;
}

DiaryLunar::Date DiaryLunar::fromSolar(const QDate& date) {
    Date result;
    if (!isSupported(date)) return result;
    int offset = int(baseDate().daysTo(date));
    for (int year = 1900; year <= 2100; ++year) {
        const int days = yearDays(year);
        if (offset >= days) {
            offset -= days;
            continue;
        }
        for (int month = 1; month <= 12; ++month) {
            const int normalDays = monthDays(year, month);
            if (offset < normalDays) {
                result.year = year;
                result.month = month;
                result.day = offset + 1;
                result.leap = false;
                return result;
            }
            offset -= normalDays;
            if (leapMonth(year) == month) {
                const int extraDays = leapDays(year);
                if (offset < extraDays) {
                    result.year = year;
                    result.month = month;
                    result.day = offset + 1;
                    result.leap = true;
                    return result;
                }
                offset -= extraDays;
            }
        }
    }
    return result;
}

QDate DiaryLunar::toSolar(int lunarYear, int lunarMonth, int lunarDay, bool leap) {
    if (lunarYear < 1900 || lunarYear > 2100 || lunarMonth < 1 || lunarMonth > 12) return QDate();
    const int maxDay = leap ? leapDays(lunarYear) : monthDays(lunarYear, lunarMonth);
    if (lunarDay < 1 || lunarDay > maxDay) return QDate();
    if (leap && leapMonth(lunarYear) != lunarMonth) return QDate();
    int offset = 0;
    for (int year = 1900; year < lunarYear; ++year) offset += yearDays(year);
    for (int month = 1; month < lunarMonth; ++month) {
        offset += monthDays(lunarYear, month);
        if (leapMonth(lunarYear) == month) offset += leapDays(lunarYear);
    }
    if (leap) offset += monthDays(lunarYear, lunarMonth);
    offset += lunarDay - 1;
    return baseDate().addDays(offset);
}

QString DiaryLunar::dayName(int lunarDay) {
    static const QStringList names = {
        QString(), QStringLiteral("初一"), QStringLiteral("初二"), QStringLiteral("初三"),
        QStringLiteral("初四"), QStringLiteral("初五"), QStringLiteral("初六"), QStringLiteral("初七"),
        QStringLiteral("初八"), QStringLiteral("初九"), QStringLiteral("初十"), QStringLiteral("十一"),
        QStringLiteral("十二"), QStringLiteral("十三"), QStringLiteral("十四"), QStringLiteral("十五"),
        QStringLiteral("十六"), QStringLiteral("十七"), QStringLiteral("十八"), QStringLiteral("十九"),
        QStringLiteral("二十"), QStringLiteral("廿一"), QStringLiteral("廿二"), QStringLiteral("廿三"),
        QStringLiteral("廿四"), QStringLiteral("廿五"), QStringLiteral("廿六"), QStringLiteral("廿七"),
        QStringLiteral("廿八"), QStringLiteral("廿九"), QStringLiteral("三十")};
    if (lunarDay < 1 || lunarDay >= names.size()) return QString();
    return names.at(lunarDay);
}

QString DiaryLunar::monthName(int lunarMonth, bool leap) {
    static const QStringList names = {
        QString(), QStringLiteral("正月"), QStringLiteral("二月"), QStringLiteral("三月"),
        QStringLiteral("四月"), QStringLiteral("五月"), QStringLiteral("六月"), QStringLiteral("七月"),
        QStringLiteral("八月"), QStringLiteral("九月"), QStringLiteral("十月"), QStringLiteral("冬月"),
        QStringLiteral("腊月")};
    if (lunarMonth < 1 || lunarMonth >= names.size()) return QString();
    return (leap ? QStringLiteral("闰") : QString()) + names.at(lunarMonth);
}

QString DiaryLunar::dateText(const QDate& date) {
    const Date lunar = fromSolar(date);
    if (lunar.year == 0) return QString();
    return monthName(lunar.month, lunar.leap) + dayName(lunar.day);
}

QString DiaryLunar::festival(const QDate& date) {
    const Date lunar = fromSolar(date);
    if (lunar.year != 0) {
        const QString lunarName = lunarFestival(lunar);
        if (!lunarName.isEmpty()) return lunarName;
    }
    return solarFestival(date);
}

QString DiaryLunar::shortDayText(const QDate& date) {
    const Date lunar = fromSolar(date);
    if (lunar.year == 0) return QString();
    const QString lunarName = lunarFestival(lunar);
    if (!lunarName.isEmpty()) return lunarName;
    const QString solarName = solarFestival(date);
    if (!solarName.isEmpty()) return solarName;
    return dayName(lunar.day);
}

QString DiaryLunar::ganzhiYear(int lunarYear) {
    if (lunarYear < 1900 || lunarYear > 2100) return QString();
    const int stem = ((lunarYear - 4) % 10 + 10) % 10;
    const int branch = ((lunarYear - 4) % 12 + 12) % 12;
    return heavenlyStems().at(stem) + earthlyBranches().at(branch);
}

QString DiaryLunar::zodiac(int lunarYear) {
    if (lunarYear < 1900 || lunarYear > 2100) return QString();
    return animals().at(((lunarYear - 4) % 12 + 12) % 12);
}

QString DiaryLunar::fullText(const QDate& date) {
    const Date lunar = fromSolar(date);
    if (lunar.year == 0) return QString();
    return QStringLiteral("农历%1年%2%3")
        .arg(ganzhiYear(lunar.year), monthName(lunar.month, lunar.leap), dayName(lunar.day));
}

int DiaryLunar::ageMonths(const QDate& birthDate, const QDate& today) {
    if (!birthDate.isValid() || !today.isValid()) return 0;
    return (today.year() - birthDate.year()) * 12 + (today.month() - birthDate.month())
        - (today.day() < birthDate.day() ? 1 : 0);
}
