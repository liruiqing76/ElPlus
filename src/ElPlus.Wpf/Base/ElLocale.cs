using System.Globalization;
using System.Windows;

namespace ElPlus;

/// <summary>
/// 内置文案语言包。库内所有默认文案（空态、加载、分页、日期面板、上传、消息框等）都从这里读取，
/// 控件显式设置的 <c>EmptyText</c> / <c>Content</c> / <c>Placeholder</c> 等属性优先级更高。
/// <para>
/// 使用方式：启动时设置 <c>ElConfig.DefaultLocale = ElLocale.EnUS</c> 切换全局语言，
/// 或在局部子树用 <c>el:ElConfigScope.Locale="en-US"</c>（需要传入 <see cref="EnUS"/> 实例）覆盖。
/// </para>
/// </summary>
public sealed class ElLocale
{
    private static readonly IReadOnlyDictionary<string, string> ZhValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "暂无数据",
        ["el.common.noData"] = "无数据",
        ["el.common.loading"] = "加载中",
        ["el.common.loadingEllipsis"] = "加载中…",
        ["el.common.confirm"] = "确定",
        ["el.common.cancel"] = "取消",
        ["el.common.reset"] = "重置",
        ["el.common.clear"] = "清空",
        ["el.common.today"] = "今天",
        ["el.common.now"] = "此刻",
        ["el.common.preview"] = "预览",
        ["el.pagination.total"] = "共 {0} 条",
        ["el.pagination.goto"] = "前往",
        ["el.pagination.page"] = "页",
        ["el.datepicker.week"] = "{0} 年 第 {1} 周",
        ["el.datepicker.weekdays"] = "日,一,二,三,四,五,六",
        ["el.datepicker.time"] = "时间",
        ["el.datepicker.start"] = "开始",
        ["el.datepicker.end"] = "结束",
        ["el.calendar.year"] = "{0} 年",
        ["el.calendar.yearMonth"] = "{0} 年 {1} 月",
        ["el.messagebox.inputError"] = "输入的数据不合法!",
        ["el.upload.drag"] = "将文件拖到此处，或",
        ["el.upload.click"] = "点击上传",
        ["el.upload.noTransport"] = "未配置上传传输器",
        ["el.upload.allFiles"] = "所有文件|*.*",
        ["el.upload.allowedFiles"] = "允许的文件",
        ["el.table.filterReset"] = "重置",
        ["el.table.filterConfirm"] = "确定",
        ["el.input.minLength"] = "{0}长度不能少于 {1} 个字符",
        ["el.tabs.newTab"] = "新标签",
        ["el.colorpicker.eyedropper"] = "吸管取色",
        ["el.inputTag.placeholder"] = "请输入后按回车添加",
        ["el.mention.placeholder"] = "输入 @ 提及成员",
        ["el.richText.placeholder"] = "请输入内容",
        ["el.markdown.preview"] = "预览",
        ["el.markdown.edit"] = "编辑",
        ["el.markdown.split"] = "分屏",
        ["el.form.required"] = "{0}不能为空",
        ["el.form.len"] = "{0}长度不合法",
        ["el.form.minLen"] = "{0}长度不能少于 {1} 个字符",
        ["el.form.maxLen"] = "{0}长度不能超过 {1} 个字符",
        ["el.form.pattern"] = "{0}格式不正确",
        ["el.form.number"] = "{0}必须是数字",
        ["el.form.min"] = "{0}不能小于 {1}",
        ["el.form.max"] = "{0}不能大于 {1}",
        ["el.image.error"] = "加载失败",
        ["el.image.prev"] = "上一张",
        ["el.image.next"] = "下一张",
        ["el.image.zoomIn"] = "放大",
        ["el.image.zoomOut"] = "缩小",
        ["el.image.close"] = "关闭",
        ["el.transfer.leftTitle"] = "列表 1",
        ["el.transfer.rightTitle"] = "列表 2",
        ["el.transfer.filterPlaceholder"] = "请输入搜索内容",
        ["el.upload.exceed"] = "文件大小超过限制（最大 {0}）",
        ["el.upload.typeInvalid"] = "文件类型不合法",
        ["el.upload.failed"] = "上传失败",
        ["el.upload.cancelled"] = "已被 BeforeUpload 取消",
        ["el.a11y.closeDialog"] = "关闭对话框",
        ["el.a11y.closeDrawer"] = "关闭抽屉",
        ["el.a11y.closeMessageBox"] = "关闭消息框",
        ["el.a11y.closeAlert"] = "关闭提示",
        ["el.a11y.closeNotification"] = "关闭通知",
        ["el.a11y.closeMessage"] = "关闭消息",
        ["el.a11y.removeTag"] = "移除标签",
        ["el.tour.prev"] = "上一步",
        ["el.tour.next"] = "下一步",
        ["el.tour.finish"] = "完成",
        ["el.tour.skip"] = "跳过",
    };

    private static readonly IReadOnlyDictionary<string, string> EnValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "No Data",
        ["el.common.noData"] = "No data",
        ["el.common.loading"] = "Loading",
        ["el.common.loadingEllipsis"] = "Loading…",
        ["el.common.confirm"] = "OK",
        ["el.common.cancel"] = "Cancel",
        ["el.common.reset"] = "Reset",
        ["el.common.clear"] = "Clear",
        ["el.common.today"] = "Today",
        ["el.common.now"] = "Now",
        ["el.common.preview"] = "Preview",
        ["el.pagination.total"] = "Total {0}",
        ["el.pagination.goto"] = "Go to",
        ["el.pagination.page"] = "page",
        ["el.datepicker.week"] = "Week {1} of {0}",
        ["el.datepicker.weekdays"] = "Sun,Mon,Tue,Wed,Thu,Fri,Sat",
        ["el.datepicker.time"] = "Time",
        ["el.datepicker.start"] = "Start",
        ["el.datepicker.end"] = "End",
        ["el.calendar.year"] = "{0}",
        ["el.calendar.yearMonth"] = "{1}/{0}",
        ["el.messagebox.inputError"] = "Invalid input!",
        ["el.upload.drag"] = "Drop files here, or",
        ["el.upload.click"] = "Click to upload",
        ["el.upload.noTransport"] = "No upload transport configured",
        ["el.upload.allFiles"] = "All files|*.*",
        ["el.upload.allowedFiles"] = "Allowed files",
        ["el.table.filterReset"] = "Reset",
        ["el.table.filterConfirm"] = "OK",
        ["el.input.minLength"] = "{0} must be at least {1} characters",
        ["el.tabs.newTab"] = "New Tab",
        ["el.colorpicker.eyedropper"] = "Pick color",
        ["el.inputTag.placeholder"] = "Type and press Enter to add",
        ["el.mention.placeholder"] = "Type @ to mention",
        ["el.richText.placeholder"] = "Please enter content",
        ["el.markdown.preview"] = "Preview",
        ["el.markdown.edit"] = "Edit",
        ["el.markdown.split"] = "Split",
        ["el.form.required"] = "{0} is required",
        ["el.form.len"] = "{0} has an invalid length",
        ["el.form.minLen"] = "{0} must be at least {1} characters",
        ["el.form.maxLen"] = "{0} must be at most {1} characters",
        ["el.form.pattern"] = "{0} has an invalid format",
        ["el.form.number"] = "{0} must be a number",
        ["el.form.min"] = "{0} must be no less than {1}",
        ["el.form.max"] = "{0} must be no greater than {1}",
        ["el.image.error"] = "Failed to load",
        ["el.image.prev"] = "Previous",
        ["el.image.next"] = "Next",
        ["el.image.zoomIn"] = "Zoom in",
        ["el.image.zoomOut"] = "Zoom out",
        ["el.image.close"] = "Close",
        ["el.transfer.leftTitle"] = "List 1",
        ["el.transfer.rightTitle"] = "List 2",
        ["el.transfer.filterPlaceholder"] = "Search",
        ["el.upload.exceed"] = "File size exceeds the limit (max {0})",
        ["el.upload.typeInvalid"] = "Invalid file type",
        ["el.upload.failed"] = "Upload failed",
        ["el.upload.cancelled"] = "Cancelled by BeforeUpload",
        ["el.a11y.closeDialog"] = "Close dialog",
        ["el.a11y.closeDrawer"] = "Close drawer",
        ["el.a11y.closeMessageBox"] = "Close message box",
        ["el.a11y.closeAlert"] = "Close alert",
        ["el.a11y.closeNotification"] = "Close notification",
        ["el.a11y.closeMessage"] = "Close message",
        ["el.a11y.removeTag"] = "Remove tag",
        ["el.tour.prev"] = "Previous",
        ["el.tour.next"] = "Next",
        ["el.tour.finish"] = "Finish",
        ["el.tour.skip"] = "Skip",
    };

    private static readonly IReadOnlyDictionary<string, string> ZhTwValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "暫無資料",
        ["el.common.noData"] = "無資料",
        ["el.common.loading"] = "載入中",
        ["el.common.loadingEllipsis"] = "載入中…",
        ["el.common.confirm"] = "確定",
        ["el.common.cancel"] = "取消",
        ["el.common.reset"] = "重設",
        ["el.common.clear"] = "清空",
        ["el.common.today"] = "今天",
        ["el.common.now"] = "此刻",
        ["el.common.preview"] = "預覽",
        ["el.pagination.total"] = "共 {0} 筆",
        ["el.pagination.goto"] = "前往",
        ["el.pagination.page"] = "頁",
        ["el.datepicker.week"] = "{0} 年 第 {1} 週",
        ["el.datepicker.weekdays"] = "日,一,二,三,四,五,六",
        ["el.datepicker.time"] = "時間",
        ["el.datepicker.start"] = "開始",
        ["el.datepicker.end"] = "結束",
        ["el.calendar.year"] = "{0} 年",
        ["el.calendar.yearMonth"] = "{0} 年 {1} 月",
        ["el.messagebox.inputError"] = "輸入的資料不合法!",
        ["el.upload.drag"] = "將檔案拖曳到此處，或",
        ["el.upload.click"] = "點擊上傳",
        ["el.upload.noTransport"] = "未設定上傳傳輸器",
        ["el.upload.allFiles"] = "所有檔案|*.*",
        ["el.upload.allowedFiles"] = "允許的檔案",
        ["el.table.filterReset"] = "重設",
        ["el.table.filterConfirm"] = "確定",
        ["el.input.minLength"] = "{0}長度不能少於 {1} 個字元",
        ["el.tabs.newTab"] = "新分頁",
        ["el.colorpicker.eyedropper"] = "滴管取色",
        ["el.inputTag.placeholder"] = "請輸入後按 Enter 新增",
        ["el.mention.placeholder"] = "輸入 @ 提及成員",
        ["el.richText.placeholder"] = "請輸入內容",
        ["el.markdown.preview"] = "預覽",
        ["el.markdown.edit"] = "編輯",
        ["el.markdown.split"] = "分屏",
        ["el.form.required"] = "{0}不能為空",
        ["el.form.len"] = "{0}長度不合法",
        ["el.form.minLen"] = "{0}長度不能少於 {1} 個字元",
        ["el.form.maxLen"] = "{0}長度不能超過 {1} 個字元",
        ["el.form.pattern"] = "{0}格式不正確",
        ["el.form.number"] = "{0}必須是數字",
        ["el.form.min"] = "{0}不能小於 {1}",
        ["el.form.max"] = "{0}不能大於 {1}",
        ["el.image.error"] = "載入失敗",
        ["el.image.prev"] = "上一張",
        ["el.image.next"] = "下一張",
        ["el.image.zoomIn"] = "放大",
        ["el.image.zoomOut"] = "縮小",
        ["el.image.close"] = "關閉",
        ["el.transfer.leftTitle"] = "清單 1",
        ["el.transfer.rightTitle"] = "清單 2",
        ["el.transfer.filterPlaceholder"] = "請輸入搜尋內容",
        ["el.upload.exceed"] = "檔案大小超過限制（最大 {0}）",
        ["el.upload.typeInvalid"] = "檔案類型不合法",
        ["el.upload.failed"] = "上傳失敗",
        ["el.upload.cancelled"] = "已被 BeforeUpload 取消",
        ["el.a11y.closeDialog"] = "關閉對話框",
        ["el.a11y.closeDrawer"] = "關閉抽屜",
        ["el.a11y.closeMessageBox"] = "關閉訊息框",
        ["el.a11y.closeAlert"] = "關閉提示",
        ["el.a11y.closeNotification"] = "關閉通知",
        ["el.a11y.closeMessage"] = "關閉訊息",
        ["el.a11y.removeTag"] = "移除標籤",
        ["el.tour.prev"] = "上一步",
        ["el.tour.next"] = "下一步",
        ["el.tour.finish"] = "完成",
        ["el.tour.skip"] = "略過",
    };

    private static readonly IReadOnlyDictionary<string, string> JaValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "データがありません",
        ["el.common.noData"] = "データなし",
        ["el.common.loading"] = "読み込み中",
        ["el.common.loadingEllipsis"] = "読み込み中…",
        ["el.common.confirm"] = "OK",
        ["el.common.cancel"] = "キャンセル",
        ["el.common.reset"] = "リセット",
        ["el.common.clear"] = "クリア",
        ["el.common.today"] = "今日",
        ["el.common.now"] = "現在",
        ["el.common.preview"] = "プレビュー",
        ["el.pagination.total"] = "全 {0} 件",
        ["el.pagination.goto"] = "移動",
        ["el.pagination.page"] = "ページ",
        ["el.datepicker.week"] = "{0} 年 第 {1} 週",
        ["el.datepicker.weekdays"] = "日,月,火,水,木,金,土",
        ["el.datepicker.time"] = "時刻",
        ["el.datepicker.start"] = "開始",
        ["el.datepicker.end"] = "終了",
        ["el.calendar.year"] = "{0} 年",
        ["el.calendar.yearMonth"] = "{0} 年 {1} 月",
        ["el.messagebox.inputError"] = "入力データが正しくありません!",
        ["el.upload.drag"] = "ここにファイルをドラッグ、または",
        ["el.upload.click"] = "クリックしてアップロード",
        ["el.upload.noTransport"] = "アップロードトランスポートが未設定です",
        ["el.upload.allFiles"] = "すべてのファイル|*.*",
        ["el.upload.allowedFiles"] = "許可されたファイル",
        ["el.table.filterReset"] = "リセット",
        ["el.table.filterConfirm"] = "OK",
        ["el.input.minLength"] = "{0}は {1} 文字以上必要です",
        ["el.tabs.newTab"] = "新しいタブ",
        ["el.colorpicker.eyedropper"] = "スポイトで色を取得",
        ["el.inputTag.placeholder"] = "入力して Enter で追加",
        ["el.mention.placeholder"] = "@ でメンション",
        ["el.richText.placeholder"] = "内容を入力してください",
        ["el.markdown.preview"] = "プレビュー",
        ["el.markdown.edit"] = "編集",
        ["el.markdown.split"] = "分割",
        ["el.form.required"] = "{0}は必須です",
        ["el.form.len"] = "{0}の長さが不正です",
        ["el.form.minLen"] = "{0}は {1} 文字以上必要です",
        ["el.form.maxLen"] = "{0}は {1} 文字以下にしてください",
        ["el.form.pattern"] = "{0}の形式が正しくありません",
        ["el.form.number"] = "{0}は数値である必要があります",
        ["el.form.min"] = "{0}は {1} 以上にしてください",
        ["el.form.max"] = "{0}は {1} 以下にしてください",
        ["el.image.error"] = "読み込みに失敗しました",
        ["el.image.prev"] = "前へ",
        ["el.image.next"] = "次へ",
        ["el.image.zoomIn"] = "拡大",
        ["el.image.zoomOut"] = "縮小",
        ["el.image.close"] = "閉じる",
        ["el.transfer.leftTitle"] = "リスト 1",
        ["el.transfer.rightTitle"] = "リスト 2",
        ["el.transfer.filterPlaceholder"] = "検索キーワードを入力",
        ["el.upload.exceed"] = "ファイルサイズが上限（最大 {0}）を超えています",
        ["el.upload.typeInvalid"] = "ファイルの種類が不正です",
        ["el.upload.failed"] = "アップロードに失敗しました",
        ["el.upload.cancelled"] = "BeforeUpload によりキャンセルされました",
        ["el.a11y.closeDialog"] = "ダイアログを閉じる",
        ["el.a11y.closeDrawer"] = "ドロワーを閉じる",
        ["el.a11y.closeMessageBox"] = "メッセージボックスを閉じる",
        ["el.a11y.closeAlert"] = "アラートを閉じる",
        ["el.a11y.closeNotification"] = "通知を閉じる",
        ["el.a11y.closeMessage"] = "メッセージを閉じる",
        ["el.a11y.removeTag"] = "タグを削除",
        ["el.tour.prev"] = "前へ",
        ["el.tour.next"] = "次へ",
        ["el.tour.finish"] = "完了",
        ["el.tour.skip"] = "スキップ",
    };

    private static readonly IReadOnlyDictionary<string, string> KoValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "데이터 없음",
        ["el.common.noData"] = "데이터 없음",
        ["el.common.loading"] = "로딩 중",
        ["el.common.loadingEllipsis"] = "로딩 중…",
        ["el.common.confirm"] = "확인",
        ["el.common.cancel"] = "취소",
        ["el.common.reset"] = "초기화",
        ["el.common.clear"] = "지우기",
        ["el.common.today"] = "오늘",
        ["el.common.now"] = "지금",
        ["el.common.preview"] = "미리보기",
        ["el.pagination.total"] = "총 {0}개",
        ["el.pagination.goto"] = "이동",
        ["el.pagination.page"] = "페이지",
        ["el.datepicker.week"] = "{0}년 {1}주",
        ["el.datepicker.weekdays"] = "일,월,화,수,목,금,토",
        ["el.datepicker.time"] = "시간",
        ["el.datepicker.start"] = "시작",
        ["el.datepicker.end"] = "종료",
        ["el.calendar.year"] = "{0}년",
        ["el.calendar.yearMonth"] = "{0}년 {1}월",
        ["el.messagebox.inputError"] = "입력한 데이터가 올바르지 않습니다!",
        ["el.upload.drag"] = "파일을 여기로 끌어다 놓거나",
        ["el.upload.click"] = "클릭하여 업로드",
        ["el.upload.noTransport"] = "업로드 전송기가 설정되지 않았습니다",
        ["el.upload.allFiles"] = "모든 파일|*.*",
        ["el.upload.allowedFiles"] = "허용된 파일",
        ["el.table.filterReset"] = "초기화",
        ["el.table.filterConfirm"] = "확인",
        ["el.input.minLength"] = "{0}은(는) {1}자 이상이어야 합니다",
        ["el.tabs.newTab"] = "새 탭",
        ["el.colorpicker.eyedropper"] = "스포이드로 색상 선택",
        ["el.inputTag.placeholder"] = "입력 후 Enter로 추가",
        ["el.mention.placeholder"] = "@ 입력하여 멘션",
        ["el.richText.placeholder"] = "내용을 입력하세요",
        ["el.markdown.preview"] = "미리보기",
        ["el.markdown.edit"] = "편집",
        ["el.markdown.split"] = "분할",
        ["el.form.required"] = "{0}은(는) 필수입니다",
        ["el.form.len"] = "{0}의 길이가 올바르지 않습니다",
        ["el.form.minLen"] = "{0}은(는) {1}자 이상이어야 합니다",
        ["el.form.maxLen"] = "{0}은(는) {1}자 이하여야 합니다",
        ["el.form.pattern"] = "{0}의 형식이 올바르지 않습니다",
        ["el.form.number"] = "{0}은(는) 숫자여야 합니다",
        ["el.form.min"] = "{0}은(는) {1} 이상이어야 합니다",
        ["el.form.max"] = "{0}은(는) {1} 이하여야 합니다",
        ["el.image.error"] = "불러오기 실패",
        ["el.image.prev"] = "이전",
        ["el.image.next"] = "다음",
        ["el.image.zoomIn"] = "확대",
        ["el.image.zoomOut"] = "축소",
        ["el.image.close"] = "닫기",
        ["el.transfer.leftTitle"] = "목록 1",
        ["el.transfer.rightTitle"] = "목록 2",
        ["el.transfer.filterPlaceholder"] = "검색어 입력",
        ["el.upload.exceed"] = "파일 크기가 제한(최대 {0})을 초과했습니다",
        ["el.upload.typeInvalid"] = "파일 형식이 올바르지 않습니다",
        ["el.upload.failed"] = "업로드 실패",
        ["el.upload.cancelled"] = "BeforeUpload에 의해 취소됨",
        ["el.a11y.closeDialog"] = "대화상자 닫기",
        ["el.a11y.closeDrawer"] = "드로어 닫기",
        ["el.a11y.closeMessageBox"] = "메시지 상자 닫기",
        ["el.a11y.closeAlert"] = "알림 닫기",
        ["el.a11y.closeNotification"] = "알림 닫기",
        ["el.a11y.closeMessage"] = "메시지 닫기",
        ["el.a11y.removeTag"] = "태그 제거",
        ["el.tour.prev"] = "이전",
        ["el.tour.next"] = "다음",
        ["el.tour.finish"] = "완료",
        ["el.tour.skip"] = "건너뛰기",
    };

    private static readonly IReadOnlyDictionary<string, string> FrValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "Aucune donnée",
        ["el.common.noData"] = "Aucune donnée",
        ["el.common.loading"] = "Chargement",
        ["el.common.loadingEllipsis"] = "Chargement…",
        ["el.common.confirm"] = "OK",
        ["el.common.cancel"] = "Annuler",
        ["el.common.reset"] = "Réinitialiser",
        ["el.common.clear"] = "Effacer",
        ["el.common.today"] = "Aujourd'hui",
        ["el.common.now"] = "Maintenant",
        ["el.common.preview"] = "Aperçu",
        ["el.pagination.total"] = "Total {0}",
        ["el.pagination.goto"] = "Aller à",
        ["el.pagination.page"] = "page",
        ["el.datepicker.week"] = "Semaine {1} de {0}",
        ["el.datepicker.weekdays"] = "Dim,Lun,Mar,Mer,Jeu,Ven,Sam",
        ["el.datepicker.time"] = "Heure",
        ["el.datepicker.start"] = "Début",
        ["el.datepicker.end"] = "Fin",
        ["el.calendar.year"] = "{0}",
        ["el.calendar.yearMonth"] = "{1}/{0}",
        ["el.messagebox.inputError"] = "Saisie invalide !",
        ["el.upload.drag"] = "Déposez les fichiers ici, ou",
        ["el.upload.click"] = "Cliquez pour téléverser",
        ["el.upload.noTransport"] = "Aucun transport de téléversement configuré",
        ["el.upload.allFiles"] = "Tous les fichiers|*.*",
        ["el.upload.allowedFiles"] = "Fichiers autorisés",
        ["el.table.filterReset"] = "Réinitialiser",
        ["el.table.filterConfirm"] = "OK",
        ["el.input.minLength"] = "{0} doit contenir au moins {1} caractères",
        ["el.tabs.newTab"] = "Nouvel onglet",
        ["el.colorpicker.eyedropper"] = "Pipette",
        ["el.inputTag.placeholder"] = "Saisissez puis appuyez sur Entrée",
        ["el.mention.placeholder"] = "Saisissez @ pour mentionner",
        ["el.richText.placeholder"] = "Veuillez saisir du contenu",
        ["el.markdown.preview"] = "Aperçu",
        ["el.markdown.edit"] = "Modifier",
        ["el.markdown.split"] = "Fractionner",
        ["el.form.required"] = "{0} est obligatoire",
        ["el.form.len"] = "Longueur de {0} invalide",
        ["el.form.minLen"] = "{0} doit contenir au moins {1} caractères",
        ["el.form.maxLen"] = "{0} doit contenir au plus {1} caractères",
        ["el.form.pattern"] = "Format de {0} invalide",
        ["el.form.number"] = "{0} doit être un nombre",
        ["el.form.min"] = "{0} doit être supérieur ou égal à {1}",
        ["el.form.max"] = "{0} doit être inférieur ou égal à {1}",
        ["el.image.error"] = "Échec du chargement",
        ["el.image.prev"] = "Précédent",
        ["el.image.next"] = "Suivant",
        ["el.image.zoomIn"] = "Zoom avant",
        ["el.image.zoomOut"] = "Zoom arrière",
        ["el.image.close"] = "Fermer",
        ["el.transfer.leftTitle"] = "Liste 1",
        ["el.transfer.rightTitle"] = "Liste 2",
        ["el.transfer.filterPlaceholder"] = "Rechercher",
        ["el.upload.exceed"] = "Taille du fichier dépassée (max {0})",
        ["el.upload.typeInvalid"] = "Type de fichier invalide",
        ["el.upload.failed"] = "Échec du téléversement",
        ["el.upload.cancelled"] = "Annulé par BeforeUpload",
        ["el.a11y.closeDialog"] = "Fermer la boîte de dialogue",
        ["el.a11y.closeDrawer"] = "Fermer le tiroir",
        ["el.a11y.closeMessageBox"] = "Fermer la boîte de message",
        ["el.a11y.closeAlert"] = "Fermer l'alerte",
        ["el.a11y.closeNotification"] = "Fermer la notification",
        ["el.a11y.closeMessage"] = "Fermer le message",
        ["el.a11y.removeTag"] = "Retirer l'étiquette",
        ["el.tour.prev"] = "Précédent",
        ["el.tour.next"] = "Suivant",
        ["el.tour.finish"] = "Terminer",
        ["el.tour.skip"] = "Passer",
    };

    private static readonly IReadOnlyDictionary<string, string> DeValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "Keine Daten",
        ["el.common.noData"] = "Keine Daten",
        ["el.common.loading"] = "Wird geladen",
        ["el.common.loadingEllipsis"] = "Wird geladen…",
        ["el.common.confirm"] = "OK",
        ["el.common.cancel"] = "Abbrechen",
        ["el.common.reset"] = "Zurücksetzen",
        ["el.common.clear"] = "Leeren",
        ["el.common.today"] = "Heute",
        ["el.common.now"] = "Jetzt",
        ["el.common.preview"] = "Vorschau",
        ["el.pagination.total"] = "Insgesamt {0}",
        ["el.pagination.goto"] = "Gehe zu",
        ["el.pagination.page"] = "Seite",
        ["el.datepicker.week"] = "Woche {1} von {0}",
        ["el.datepicker.weekdays"] = "So,Mo,Di,Mi,Do,Fr,Sa",
        ["el.datepicker.time"] = "Uhrzeit",
        ["el.datepicker.start"] = "Start",
        ["el.datepicker.end"] = "Ende",
        ["el.calendar.year"] = "{0}",
        ["el.calendar.yearMonth"] = "{1}/{0}",
        ["el.messagebox.inputError"] = "Ungültige Eingabe!",
        ["el.upload.drag"] = "Dateien hierher ziehen oder",
        ["el.upload.click"] = "zum Hochladen klicken",
        ["el.upload.noTransport"] = "Kein Upload-Transport konfiguriert",
        ["el.upload.allFiles"] = "Alle Dateien|*.*",
        ["el.upload.allowedFiles"] = "Erlaubte Dateien",
        ["el.table.filterReset"] = "Zurücksetzen",
        ["el.table.filterConfirm"] = "OK",
        ["el.input.minLength"] = "{0} muss mindestens {1} Zeichen lang sein",
        ["el.tabs.newTab"] = "Neuer Tab",
        ["el.colorpicker.eyedropper"] = "Pipette",
        ["el.inputTag.placeholder"] = "Eingeben und Enter zum Hinzufügen",
        ["el.mention.placeholder"] = "@ eingeben zum Erwähnen",
        ["el.richText.placeholder"] = "Bitte Inhalt eingeben",
        ["el.markdown.preview"] = "Vorschau",
        ["el.markdown.edit"] = "Bearbeiten",
        ["el.markdown.split"] = "Geteilt",
        ["el.form.required"] = "{0} ist erforderlich",
        ["el.form.len"] = "Ungültige Länge für {0}",
        ["el.form.minLen"] = "{0} muss mindestens {1} Zeichen lang sein",
        ["el.form.maxLen"] = "{0} darf höchstens {1} Zeichen lang sein",
        ["el.form.pattern"] = "Ungültiges Format für {0}",
        ["el.form.number"] = "{0} muss eine Zahl sein",
        ["el.form.min"] = "{0} darf nicht kleiner als {1} sein",
        ["el.form.max"] = "{0} darf nicht größer als {1} sein",
        ["el.image.error"] = "Laden fehlgeschlagen",
        ["el.image.prev"] = "Zurück",
        ["el.image.next"] = "Weiter",
        ["el.image.zoomIn"] = "Vergrößern",
        ["el.image.zoomOut"] = "Verkleinern",
        ["el.image.close"] = "Schließen",
        ["el.transfer.leftTitle"] = "Liste 1",
        ["el.transfer.rightTitle"] = "Liste 2",
        ["el.transfer.filterPlaceholder"] = "Suchen",
        ["el.upload.exceed"] = "Dateigröße überschreitet das Limit (max. {0})",
        ["el.upload.typeInvalid"] = "Ungültiger Dateityp",
        ["el.upload.failed"] = "Hochladen fehlgeschlagen",
        ["el.upload.cancelled"] = "Durch BeforeUpload abgebrochen",
        ["el.a11y.closeDialog"] = "Dialog schließen",
        ["el.a11y.closeDrawer"] = "Schublade schließen",
        ["el.a11y.closeMessageBox"] = "Meldungsfeld schließen",
        ["el.a11y.closeAlert"] = "Hinweis schließen",
        ["el.a11y.closeNotification"] = "Benachrichtigung schließen",
        ["el.a11y.closeMessage"] = "Meldung schließen",
        ["el.a11y.removeTag"] = "Tag entfernen",
        ["el.tour.prev"] = "Zurück",
        ["el.tour.next"] = "Weiter",
        ["el.tour.finish"] = "Fertig",
        ["el.tour.skip"] = "Überspringen",
    };

    private static readonly IReadOnlyDictionary<string, string> EsValues = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["el.common.empty"] = "Sin datos",
        ["el.common.noData"] = "Sin datos",
        ["el.common.loading"] = "Cargando",
        ["el.common.loadingEllipsis"] = "Cargando…",
        ["el.common.confirm"] = "Aceptar",
        ["el.common.cancel"] = "Cancelar",
        ["el.common.reset"] = "Restablecer",
        ["el.common.clear"] = "Limpiar",
        ["el.common.today"] = "Hoy",
        ["el.common.now"] = "Ahora",
        ["el.common.preview"] = "Vista previa",
        ["el.pagination.total"] = "Total {0}",
        ["el.pagination.goto"] = "Ir a",
        ["el.pagination.page"] = "página",
        ["el.datepicker.week"] = "Semana {1} de {0}",
        ["el.datepicker.weekdays"] = "Dom,Lun,Mar,Mié,Jue,Vie,Sáb",
        ["el.datepicker.time"] = "Hora",
        ["el.datepicker.start"] = "Inicio",
        ["el.datepicker.end"] = "Fin",
        ["el.calendar.year"] = "{0}",
        ["el.calendar.yearMonth"] = "{1}/{0}",
        ["el.messagebox.inputError"] = "¡Datos de entrada no válidos!",
        ["el.upload.drag"] = "Arrastra los archivos aquí o",
        ["el.upload.click"] = "haz clic para subir",
        ["el.upload.noTransport"] = "No se ha configurado el transporte de subida",
        ["el.upload.allFiles"] = "Todos los archivos|*.*",
        ["el.upload.allowedFiles"] = "Archivos permitidos",
        ["el.table.filterReset"] = "Restablecer",
        ["el.table.filterConfirm"] = "Aceptar",
        ["el.input.minLength"] = "{0} debe tener al menos {1} caracteres",
        ["el.tabs.newTab"] = "Nueva pestaña",
        ["el.colorpicker.eyedropper"] = "Cuentagotas",
        ["el.inputTag.placeholder"] = "Escribe y pulsa Enter para añadir",
        ["el.mention.placeholder"] = "Escribe @ para mencionar",
        ["el.richText.placeholder"] = "Introduzca contenido",
        ["el.markdown.preview"] = "Vista previa",
        ["el.markdown.edit"] = "Editar",
        ["el.markdown.split"] = "Dividido",
        ["el.form.required"] = "{0} es obligatorio",
        ["el.form.len"] = "Longitud no válida para {0}",
        ["el.form.minLen"] = "{0} debe tener al menos {1} caracteres",
        ["el.form.maxLen"] = "{0} debe tener como máximo {1} caracteres",
        ["el.form.pattern"] = "Formato no válido para {0}",
        ["el.form.number"] = "{0} debe ser un número",
        ["el.form.min"] = "{0} no puede ser menor que {1}",
        ["el.form.max"] = "{0} no puede ser mayor que {1}",
        ["el.image.error"] = "Error al cargar",
        ["el.image.prev"] = "Anterior",
        ["el.image.next"] = "Siguiente",
        ["el.image.zoomIn"] = "Acercar",
        ["el.image.zoomOut"] = "Alejar",
        ["el.image.close"] = "Cerrar",
        ["el.transfer.leftTitle"] = "Lista 1",
        ["el.transfer.rightTitle"] = "Lista 2",
        ["el.transfer.filterPlaceholder"] = "Buscar",
        ["el.upload.exceed"] = "El tamaño del archivo supera el límite (máx. {0})",
        ["el.upload.typeInvalid"] = "Tipo de archivo no válido",
        ["el.upload.failed"] = "Error al subir",
        ["el.upload.cancelled"] = "Cancelado por BeforeUpload",
        ["el.a11y.closeDialog"] = "Cerrar diálogo",
        ["el.a11y.closeDrawer"] = "Cerrar cajón",
        ["el.a11y.closeMessageBox"] = "Cerrar cuadro de mensaje",
        ["el.a11y.closeAlert"] = "Cerrar alerta",
        ["el.a11y.closeNotification"] = "Cerrar notificación",
        ["el.a11y.closeMessage"] = "Cerrar mensaje",
        ["el.a11y.removeTag"] = "Quitar etiqueta",
        ["el.tour.prev"] = "Anterior",
        ["el.tour.next"] = "Siguiente",
        ["el.tour.finish"] = "Finalizar",
        ["el.tour.skip"] = "Saltar",
    };

    private readonly IReadOnlyDictionary<string, string> _values;

    /// <summary>创建语言包。</summary>
    /// <param name="name">语言标识（如 <c>zh-CN</c>、<c>en-US</c>）。</param>
    /// <param name="values">文案键值表；缺失的键会回落到 <see cref="ZhCN"/>。</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> 为空。</exception>
    public ElLocale(string name, IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("语言标识不能为空。", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(values);
        Name = name.Trim();
        _values = new Dictionary<string, string>(values, StringComparer.Ordinal);
    }

    /// <summary>简体中文语言包（默认）。</summary>
    public static ElLocale ZhCN { get; } = new("zh-CN", ZhValues);

    /// <summary>英文语言包。</summary>
    public static ElLocale EnUS { get; } = new("en-US", EnValues);

    /// <summary>繁体中文语言包。</summary>
    public static ElLocale ZhTW { get; } = new("zh-TW", ZhTwValues);

    /// <summary>日文语言包。</summary>
    public static ElLocale JaJP { get; } = new("ja-JP", JaValues);

    /// <summary>韩文语言包。</summary>
    public static ElLocale KoKR { get; } = new("ko-KR", KoValues);

    /// <summary>法文语言包。</summary>
    public static ElLocale FrFR { get; } = new("fr-FR", FrValues);

    /// <summary>德文语言包。</summary>
    public static ElLocale DeDE { get; } = new("de-DE", DeValues);

    /// <summary>西班牙文语言包。</summary>
    public static ElLocale EsES { get; } = new("es-ES", EsValues);

    /// <summary>全局默认语言（来自 <see cref="ElConfig.DefaultLocale"/>，未设置时为 <see cref="ZhCN"/>）。</summary>
    public static ElLocale Current => ElConfig.DefaultLocale ?? ZhCN;

    /// <summary>语言或作用域语言发生变化后触发（UI 线程）。</summary>
    public static event EventHandler? Changed;

    /// <summary>语言包标识（如 <c>zh-CN</c>）。</summary>
    public string Name { get; }

    /// <summary>按语言标识查找内置语言包（支持 zh-CN / zh-TW / en-US / ja-JP / ko-KR / fr-FR / de-DE / es-ES 前缀匹配，未知标识返回 null）。</summary>
    public static ElLocale? FromName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var normalized = name.Trim();
        if (normalized.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            return normalized.Contains("TW", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("HK", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("Hant", StringComparison.OrdinalIgnoreCase)
                ? ZhTW
                : ZhCN;
        }

        if (normalized.StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return EnUS;
        }

        if (normalized.StartsWith("ja", StringComparison.OrdinalIgnoreCase))
        {
            return JaJP;
        }

        if (normalized.StartsWith("ko", StringComparison.OrdinalIgnoreCase))
        {
            return KoKR;
        }

        if (normalized.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
        {
            return FrFR;
        }

        if (normalized.StartsWith("de", StringComparison.OrdinalIgnoreCase))
        {
            return DeDE;
        }

        if (normalized.StartsWith("es", StringComparison.OrdinalIgnoreCase))
        {
            return EsES;
        }

        return null;
    }

    /// <summary>取当前元素生效的语言包：优先本元素 / 祖先的 <see cref="ElConfigScope.LocaleProperty"/>，否则 <see cref="Current"/>。</summary>
    /// <param name="element">目标元素，可为 null。</param>
    public static ElLocale For(DependencyObject? element) =>
        element is null ? Current : ElConfigScope.GetEffectiveLocale(element);

    /// <summary>按语言包派生新语言包：以当前语言包为底，追加 / 覆盖指定键。</summary>
    public ElLocale With(params (string Key, string Value)[] overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);
        var merged = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in ZhValues)
        {
            merged[key] = Get(key);
        }

        foreach (var (key, value) in _values)
        {
            merged[key] = value;
        }

        foreach (var (key, value) in overrides)
        {
            merged[key] = value;
        }

        return new ElLocale(Name, merged);
    }

    /// <summary>取指定键的文案；缺失时回落到中文内置文案，再缺失返回键本身。</summary>
    /// <param name="key">文案键，如 <c>el.common.empty</c>。</param>
    public string Get(string key)
    {
        if (_values.TryGetValue(key, out var value))
        {
            return value;
        }

        if (ZhValues.TryGetValue(key, out var fallback))
        {
            return fallback;
        }

        return key;
    }

    /// <summary>取指定键并按 <see cref="CultureInfo.InvariantCulture"/> 格式化。</summary>
    /// <param name="key">文案键。</param>
    /// <param name="args">格式化参数。</param>
    public string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, Get(key), args);

    /// <summary>空态文案，默认「暂无数据」。</summary>
    public string EmptyText => Get("el.common.empty");

    /// <summary>无数据文案，默认「无数据」。</summary>
    public string NoDataText => Get("el.common.noData");

    /// <summary>加载中文案，默认「加载中」。</summary>
    public string LoadingText => Get("el.common.loading");

    /// <summary>加载中（带省略号）文案，默认「加载中…」。</summary>
    public string LoadingEllipsisText => Get("el.common.loadingEllipsis");

    /// <summary>确认按钮文案，默认「确定」。</summary>
    public string ConfirmText => Get("el.common.confirm");

    /// <summary>取消按钮文案，默认「取消」。</summary>
    public string CancelText => Get("el.common.cancel");

    /// <summary>重置文案，默认「重置」。</summary>
    public string ResetText => Get("el.common.reset");

    /// <summary>清空文案，默认「清空」。</summary>
    public string ClearText => Get("el.common.clear");

    /// <summary>今天文案，默认「今天」。</summary>
    public string TodayText => Get("el.common.today");

    /// <summary>此刻文案，默认「此刻」。</summary>
    public string NowText => Get("el.common.now");

    /// <summary>预览文案，默认「预览」。</summary>
    public string PreviewText => Get("el.common.preview");

    /// <summary>分页总数文案，默认「共 {0} 条」。</summary>
    public string PaginationTotal(int total) => Format("el.pagination.total", total);

    /// <summary>分页跳转前缀，默认「前往」。</summary>
    public string PaginationGoto => Get("el.pagination.goto");

    /// <summary>分页跳转后缀，默认「页」。</summary>
    public string PaginationPage => Get("el.pagination.page");

    /// <summary>周选择显示文案，默认「{0} 年 第 {1} 周」。</summary>
    public string DateWeek(int isoYear, int week) => Format("el.datepicker.week", isoYear, week);

    /// <summary>星期表头（周日起 7 项）。</summary>
    public string[] WeekDayNames => Get("el.datepicker.weekdays").Split(',');

    /// <summary>日期面板时间标签，默认「时间」。</summary>
    public string DateTimeLabel => Get("el.datepicker.time");

    /// <summary>日期面板范围开始标签，默认「开始」。</summary>
    public string DateStartLabel => Get("el.datepicker.start");

    /// <summary>日期面板范围结束标签，默认「结束」。</summary>
    public string DateEndLabel => Get("el.datepicker.end");

    /// <summary>日历年份标题，默认「{0} 年」。</summary>
    public string CalendarYear(int year) => Format("el.calendar.year", year);

    /// <summary>日历年月标题，默认「{0} 年 {1} 月」。</summary>
    public string CalendarYearMonth(int year, int month) => Format("el.calendar.yearMonth", year, month);

    /// <summary>消息框输入校验失败提示，默认「输入的数据不合法!」。</summary>
    public string MessageBoxInputError => Get("el.messagebox.inputError");

    /// <summary>上传拖拽区提示，默认「将文件拖到此处，或」。</summary>
    public string UploadDragText => Get("el.upload.drag");

    /// <summary>上传按钮文案，默认「点击上传」。</summary>
    public string UploadClickText => Get("el.upload.click");

    /// <summary>上传未配置传输器的错误文案。</summary>
    public string UploadNoTransport => Get("el.upload.noTransport");

    /// <summary>上传文件选择框默认过滤条件。</summary>
    public string UploadAllFilesFilter => Get("el.upload.allFiles");

    /// <summary>表格表头筛选重置按钮文案。</summary>
    public string TableFilterReset => Get("el.table.filterReset");

    /// <summary>表格表头筛选确认按钮文案。</summary>
    public string TableFilterConfirm => Get("el.table.filterConfirm");

    /// <summary>输入框最小长度校验文案。</summary>
    public string InputMinLength(string label, int minLength) => Format("el.input.minLength", label, minLength);

    /// <summary>标签页新增按钮默认标题。</summary>
    public string TabsNewTab => Get("el.tabs.newTab");

    /// <summary>取色器吸管按钮文案。</summary>
    public string ColorPickerEyedropper => Get("el.colorpicker.eyedropper");

    /// <summary>标签输入框默认占位文案。</summary>
    public string InputTagPlaceholder => Get("el.inputTag.placeholder");

    /// <summary>提及输入框默认占位文案。</summary>
    public string MentionPlaceholder => Get("el.mention.placeholder");

    /// <summary>富文本编辑器默认占位文案。</summary>
    public string RichTextPlaceholder => Get("el.richText.placeholder");

    /// <summary>Markdown 预览按钮文案。</summary>
    public string MarkdownPreview => Get("el.markdown.preview");

    /// <summary>Markdown 编辑按钮文案。</summary>
    public string MarkdownEdit => Get("el.markdown.edit");

    /// <summary>Markdown 分屏按钮文案。</summary>
    public string MarkdownSplit => Get("el.markdown.split");

    /// <summary>表单必填校验文案，默认「{0}不能为空」。</summary>
    public string FormRequired(string? label) => Format("el.form.required", label ?? string.Empty);

    /// <summary>表单长度校验文案，默认「{0}长度不合法」。</summary>
    public string FormLength(string label) => Format("el.form.len", label);

    /// <summary>表单最小长度校验文案，默认「{0}长度不能少于 {1}」。</summary>
    public string FormMinLength(string label, int min) => Format("el.form.minLen", label, min);

    /// <summary>表单最大长度校验文案，默认「{0}长度不能超过 {1}」。</summary>
    public string FormMaxLength(string label, int max) => Format("el.form.maxLen", label, max);

    /// <summary>表单格式校验文案，默认「{0}格式不正确」。</summary>
    public string FormPattern(string label) => Format("el.form.pattern", label);

    /// <summary>表单数字校验文案，默认「{0}必须是数字」。</summary>
    public string FormNumber(string label) => Format("el.form.number", label);

    /// <summary>表单最小值校验文案，默认「{0}不能小于 {1}」。</summary>
    public string FormMin(string label, object? min) => Format("el.form.min", label, min);

    /// <summary>表单最大值校验文案，默认「{0}不能大于 {1}」。</summary>
    public string FormMax(string label, object? max) => Format("el.form.max", label, max);

    /// <summary>图片加载失败文案，默认「加载失败」。</summary>
    public string ImageErrorText => Get("el.image.error");

    /// <summary>图片预览上一张按钮文案。</summary>
    public string ImagePrevText => Get("el.image.prev");

    /// <summary>图片预览下一张按钮文案。</summary>
    public string ImageNextText => Get("el.image.next");

    /// <summary>图片预览放大按钮文案。</summary>
    public string ImageZoomInText => Get("el.image.zoomIn");

    /// <summary>图片预览缩小按钮文案。</summary>
    public string ImageZoomOutText => Get("el.image.zoomOut");

    /// <summary>图片预览关闭按钮文案。</summary>
    public string ImageCloseText => Get("el.image.close");

    /// <summary>穿梭框左侧默认标题。</summary>
    public string TransferLeftTitle => Get("el.transfer.leftTitle");

    /// <summary>穿梭框右侧默认标题。</summary>
    public string TransferRightTitle => Get("el.transfer.rightTitle");

    /// <summary>穿梭框筛选框默认占位文案。</summary>
    public string TransferFilterPlaceholder => Get("el.transfer.filterPlaceholder");

    /// <summary>上传文件大小超限提示，默认「文件大小超过限制（最大 {0}）」。</summary>
    /// <param name="maxSize">已格式化的最大文件大小，如 <c>2 MB</c>。</param>
    public string UploadExceedSize(string maxSize) => Format("el.upload.exceed", maxSize);

    /// <summary>上传文件类型不合法提示。</summary>
    public string UploadTypeInvalidText => Get("el.upload.typeInvalid");

    /// <summary>上传失败提示。</summary>
    public string UploadFailedText => Get("el.upload.failed");

    /// <summary>上传被 BeforeUpload 取消提示。</summary>
    public string UploadCancelledText => Get("el.upload.cancelled");

    /// <summary>关闭对话框按钮的无障碍名称。</summary>
    public string CloseDialogText => Get("el.a11y.closeDialog");

    /// <summary>关闭抽屉按钮的无障碍名称。</summary>
    public string CloseDrawerText => Get("el.a11y.closeDrawer");

    /// <summary>关闭消息框按钮的无障碍名称。</summary>
    public string CloseMessageBoxText => Get("el.a11y.closeMessageBox");

    /// <summary>关闭提示按钮的无障碍名称。</summary>
    public string CloseAlertText => Get("el.a11y.closeAlert");

    /// <summary>关闭通知按钮的无障碍名称。</summary>
    public string CloseNotificationText => Get("el.a11y.closeNotification");

    /// <summary>关闭消息按钮的无障碍名称。</summary>
    public string CloseMessageText => Get("el.a11y.closeMessage");

    /// <summary>移除标签按钮的无障碍名称。</summary>
    public string RemoveTagText => Get("el.a11y.removeTag");

    /// <summary>引导上一步按钮文案。</summary>
    public string TourPrevText => Get("el.tour.prev");

    /// <summary>引导下一步按钮文案。</summary>
    public string TourNextText => Get("el.tour.next");

    /// <summary>引导完成按钮文案。</summary>
    public string TourFinishText => Get("el.tour.finish");

    /// <summary>引导跳过按钮文案。</summary>
    public string TourSkipText => Get("el.tour.skip");

    /// <summary>通知语言变化（由 <see cref="ElConfig.DefaultLocale"/> 与 <see cref="ElConfigScope"/> 调用）。</summary>
    internal static void NotifyChanged() => Changed?.Invoke(null, EventArgs.Empty);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, Dictionary<DependencyProperty, object?>> LocalizedDefaults = new();

    /// <summary>
    /// 把控件文本属性的默认值替换为当前语言包文案：仅当属性仍为默认值（或上次由本方法写入）时才替换，
    /// 用户显式设置过的值不会被覆盖。
    /// </summary>
    internal static void ApplyDefaultText(DependencyObject owner, DependencyProperty property, string key)
    {
        var map = LocalizedDefaults.GetOrCreateValue(owner);
        var current = owner.GetValue(property);
        var defaultValue = property.GetMetadata(owner.GetType()).DefaultValue;
        var hasPrevious = map.TryGetValue(property, out var previous);
        if (!Equals(current, defaultValue) && !(hasPrevious && Equals(current, previous)))
        {
            return;
        }

        var next = For(owner).Get(key);
        map[property] = next;
        if (!Equals(current, next))
        {
            owner.SetCurrentValue(property, next);
        }
    }

    /// <summary>读取文本属性：仍为默认值（或上次本地化写入的值）时返回当前语言包文案，否则返回用户显式设置的值。</summary>
    internal static string ReadDefaultText(DependencyObject owner, DependencyProperty property, string key)
    {
        var current = (string?)owner.GetValue(property) ?? string.Empty;
        var defaultValue = property.GetMetadata(owner.GetType()).DefaultValue as string;
        var isDefault = current == defaultValue
            || (LocalizedDefaults.TryGetValue(owner, out var map)
                && map.TryGetValue(property, out var previous)
                && Equals(previous, current));
        return isDefault ? For(owner).Get(key) : current;
    }
}
