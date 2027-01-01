#include "DiaryMemory.h"

#include <QPixmapCache>
#include <QtGlobal>

#ifdef Q_OS_WIN
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>
#include <psapi.h>
#endif

namespace DiaryUi {

namespace {

constexpr int kPixmapCacheLimitKb = 16 * 1024;

#ifdef Q_OS_WIN
HANDLE g_memoryJob = nullptr;
int g_memoryLimitMb = 0;
#endif

} // namespace

DiaryMemoryStats currentProcessMemory() {
    DiaryMemoryStats stats;
#ifdef Q_OS_WIN
    PROCESS_MEMORY_COUNTERS_EX counters{};
    counters.cb = sizeof(counters);
    if (GetProcessMemoryInfo(GetCurrentProcess(),
                             reinterpret_cast<PROCESS_MEMORY_COUNTERS*>(&counters),
                             sizeof(counters))) {
        constexpr double kBytesPerMb = 1024.0 * 1024.0;
        stats.workingSetMb = double(counters.WorkingSetSize) / kBytesPerMb;
        stats.peakWorkingSetMb = double(counters.PeakWorkingSetSize) / kBytesPerMb;
        stats.privateMb = double(counters.PrivateUsage) / kBytesPerMb;
    }
#endif
    return stats;
}

void configureMemoryBudget() {
    QPixmapCache::setCacheLimit(kPixmapCacheLimitKb);
}

bool limitProcessMemoryMb(int limitMb) {
#ifdef Q_OS_WIN
    if (limitMb <= 0) return g_memoryLimitMb == 0;
    const SIZE_T bytes = static_cast<SIZE_T>(limitMb) * 1024u * 1024u;
    JOBOBJECT_EXTENDED_LIMIT_INFORMATION info{};
    info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_PROCESS_MEMORY | JOB_OBJECT_LIMIT_JOB_MEMORY;
    info.ProcessMemoryLimit = bytes;
    info.JobMemoryLimit = bytes;

    if (g_memoryJob != nullptr) {
        if (!SetInformationJobObject(g_memoryJob, JobObjectExtendedLimitInformation, &info, sizeof(info))) {
            return false;
        }
        g_memoryLimitMb = limitMb;
        return true;
    }

    HANDLE job = CreateJobObjectW(nullptr, nullptr);
    if (job == nullptr) return false;
    if (!SetInformationJobObject(job, JobObjectExtendedLimitInformation, &info, sizeof(info))) {
        CloseHandle(job);
        return false;
    }
    if (!AssignProcessToJobObject(job, GetCurrentProcess())) {
        CloseHandle(job);
        return false;
    }
    g_memoryJob = job;
    g_memoryLimitMb = limitMb;
    return true;
#else
    Q_UNUSED(limitMb);
    return false;
#endif
}

int processMemoryLimitMb() {
#ifdef Q_OS_WIN
    return g_memoryLimitMb;
#else
    return 0;
#endif
}

int memoryLimitFromEnvironment() {
    const QString value = qEnvironmentVariable("ELDIARY_MEMORY_LIMIT_MB").trimmed();
    if (value.isEmpty()) return 0;
    bool ok = false;
    const int limit = value.toInt(&ok);
    return ok && limit > 0 ? limit : 0;
}

QString formatMemoryStats(const DiaryMemoryStats& stats) {
    return QStringLiteral("%1 MB（私有 %2 MB）")
        .arg(stats.workingSetMb, 0, 'f', 1)
        .arg(stats.privateMb, 0, 'f', 1);
}

} // namespace DiaryUi
