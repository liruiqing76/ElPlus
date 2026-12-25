using Xunit;

// WinForms 测试共用同一 STA 线程与全局主题 / 浮层管理器，必须串行执行避免相互干扰。
[assembly: CollectionBehavior(DisableTestParallelization = true)]
