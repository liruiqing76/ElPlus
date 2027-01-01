#pragma once

#include <QString>

namespace DiaryUi {

/** @brief 当前进程内存占用统计（单位 MB，1 MB = 1024 * 1024 字节；平台不支持时各项为 0）。 */
struct DiaryMemoryStats {
    double workingSetMb = 0.0;
    double peakWorkingSetMb = 0.0;
    double privateMb = 0.0;
};

/** @brief 读取当前进程内存统计；平台不支持时返回全 0。 */
DiaryMemoryStats currentProcessMemory();

/**
 * @brief 应用进程内存预算：限制 Qt 像素缓存上限，避免图片浏览 / 皮肤切换时缓存无限增长。
 */
void configureMemoryBudget();

/**
 * @brief 为当前进程设置内存硬上限（Windows 通过 Job Object 限制进程 / Job 提交内存）。
 * @param limitMb 内存上限（MB）；小于等于 0 表示不设置（已设置的上限不可在当前进程内撤销）。
 * @return 是否成功设置；非 Windows 平台或无法加入 Job（如嵌套 Job 受限）时返回 false。
 */
bool limitProcessMemoryMb(int limitMb);

/** @brief 当前进程已设置的内存硬上限（MB）；未设置返回 0。 */
int processMemoryLimitMb();

/** @brief 从环境变量 `ELDIARY_MEMORY_LIMIT_MB` 读取内存上限（MB）；未设置或无效返回 0。 */
int memoryLimitFromEnvironment();

/** @brief 把内存统计格式化为可读文本（如 `37.1 MB（私有 17.1 MB）`）。 */
QString formatMemoryStats(const DiaryMemoryStats& stats);

} // namespace DiaryUi
