# GAP-01 機能継承調査報告:WPF v0.3.0 → Avalonia 統合プロトタイプ

- 調査日: 2026-12-01
- 対象ワークツリー: `C:\workspace\10_worktrees\browserflip\r3r4-handover`(ブランチ `feat/unified-cross-platform-r3r4`)
- 性質: **読み取り専用の調査**。リポジトリ内のファイルは一切変更していない。本書は R5 以降の**候補**であり、確定したロードマップではない。
- 表記: `src/...` は WPF 製品/Core、`proto/...` は `prototypes/avalonia/src/...` の略。行番号は調査時点の HEAD のもの。


> **Windows 実機での追記(2026-12-01、Windows CC)**
>
> - 本書はソース読解による調査で、上位の主張(GAP-17 `ShutdownMode` 未設定、GAP-20 `TrayIcon.Clicked` 未購読、GAP-47 単一インスタンス無し)は Windows CC がコードで再確認した。
> - **GAP-18(Windows のメニュー バー)**:Windows 実機で UI Automation と Win32 `GetMenu` により、メイン ウィンドウにメニュー バーが**無い**ことを実測した(要素 0)。画面キャプチャも同じ。Owner の回答(C3 / 修正後確認)は OK であり、この不整合は [r3-r4-outcome.md §11.5](r3-r4-outcome.md) に記録した。Windows については**未実装(NOT_IMPLEMENTED)と実測で確定**、Linux は未実測。
> - WIN-D01〜D03(アイコン、通知領域アイコン、一覧の高さ)は本調査と並行して修正済み(PR #13、[r3-r4-outcome.md §11](r3-r4-outcome.md))。表中で「修正中」とある記述はその時点のもの。
> - 本書の計画・優先度はすべて **R5 以降の候補**であり、Owner 承認前に正式な Roadmap を変更しない。

---

## 1. 調査方法と根拠の範囲

### 1.1 方法

1. **WPF v0.3.0 のソースを直接読んだ**(全 47 ファイル中、機能に関わるもの全部): `App.xaml.cs`、`MainWindow.xaml(.cs)`、`SettingsWindow.xaml(.cs)`、`CompactBarWindow.xaml(.cs)`、`AboutWindow` / `Views/AboutContent`、`Views/*ViewPage.xaml`、`ViewModels/MainViewModel.cs` / `ShellViewModel.cs` / `BrowserCardViewModel.cs`、`Desktop/DesktopCoordinator.cs`(1,786 行。構造と主要メソッドを精読)、`Desktop/AutoHideController.cs`、`Desktop/DockLayout.cs`、`Desktop/Win32/Win32TrayIcon.cs` / `Win32MonitorService.cs` / `NativeMethods.cs`、`Services/UserSettings.cs` / `SingleInstance.cs` / `ThemeManager.cs` / `IconLoader.cs`、`Localization/Loc.cs`、`app.manifest`、`BrowserFlip.App.csproj`、`Resources/Strings*.resx`。
2. **Core(`src/BrowserFlip.Core`)を全部読んだ**: `BrowserDetector`、`DefaultBrowserService`、`DefaultBrowserState`、`ChangeTracker`、`PolicyInspector`、`SettingsLauncher`、`BrowserInfo`。
3. **Avalonia プロトタイプのソースを読んだ**: `Prototype.Desktop/Program.cs`、`UI/App.axaml(.cs)`、`UI/ViewModels/*`、`UI/Views/*`、`UI/Menus/*`、`UI/Platform/*`、`UI/Localization/Strings.cs`、`Platform.Windows/*`、`Platform.MacOS` / `Platform.Linux` の主要クラス(切替・カタログ・能力判定)、`macos/Info.plist`、各 csproj。
4. **否定の確認は grep で行った**(例: 単一インスタンス、ホットキー、自動起動、ログ、更新確認、`AutomationProperties`、`TrayIcon.Clicked`、`ShutdownMode`、`NativeMenu.SetMenu` の取り付け先)。「absent」と書いた項目はすべて grep で 0 件を確認している。
5. ドキュメント(`CHANGELOG.md`、`docs/backlog.md`、`requirements.md`、`r5-candidates.md`、`r3-r4-outcome.md`、`unified-architecture.md`、`user-guide.ja.md`、`windows-handover.md`、`prototypes/avalonia/README.md`)は**主張の照合用**にのみ使い、コードと食い違う箇所は §9 に記録した。

### 1.2 根拠の範囲(できなかったこと)

- **アプリの実行・目視確認はしていない**(読み取り専用の調査のため、ビルド・起動・自己診断の実行もしていない)。したがって本書の判定は**ソースコード上の根拠**に基づく。実行時挙動に依存する項目は `NOT_VERIFIED` とした。
- macOS / Linux 実機での確認はしていない。`r3-r4-outcome.md §6` の検証分類(macOS arm64 は END_TO_END、Windows は CI_RUNTIME のみ、Linux arm64 は CI + 一部デスクトップ)を引用するにとどめる。
- 進行中の Windows 欠陥 **WIN-D01(アプリ アイコン)/ WIN-D02(通知領域アイコン)/ WIN-D03(6 ブラウザー時に一覧がスクロールを要する)** は別途修正中のため、**原因・修正方法は調査していない**。行としてのみ挙げ、`NOT_VERIFIED` とした。
- テスト数(参考): WPF 側 `BrowserFlip.App.Tests` 246 件 / `BrowserFlip.Core.Tests` 60 件、プロトタイプ `BrowserFlip.Prototype.Tests` 220 件(`[Fact]`/`[Theory]` 属性の出現数を grep で数えた値。実行結果ではない)。

### 1.3 分類の定義(本書での使い方)

| 分類 | 意味 |
| --- | --- |
| `FULL_PARITY` | 両側にコード上の根拠があり、ユーザーから見た機能が同等 |
| `PARTIAL_PARITY` | Avalonia に一部ある(機能の一部欠落、または挙動差) |
| `NOT_IMPLEMENTED` | Avalonia に無い。**OS の制約ではなく単に未実装**(少なくとも 1 OS では実装可能) |
| `PLATFORM_LIMITATION` | OS/セッションの仕様上、その OS では実現できない |
| `ALTERNATIVE_REQUIRED` | その OS では WPF と同じ方式が取れず、別方式が必要(実装済みの場合を含む) |
| `OWNER_DECISION_REQUIRED` | 実装の可否・方式・要否が製品判断(WPF でも未実装の新機能を含む) |
| `NOT_VERIFIED` | コードだけでは判定できない/実行時挙動に依存する/別途調査中 |

---

## 2. 機能比較マトリクス

凡例(OS 列): ◯=実装あり / △=一部 / ×=無し / ─=該当なし / ?=未検証 / ⛔=OS 制約で不可。
「再利用」: Core=`BrowserFlip.Core` をそのまま使える、Logic=WPF のロジック(純粋クラス)を移植可能、×=新規実装。

### 2.1 ブラウザー検出・既定ブラウザー

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-01 | ブラウザー自動検出 | `Core/Detection/BrowserDetector.cs:37-60`(StartMenuInternet+RegisteredApplications、HKCU→HKLM 64/32、健全性判定) | Win: `Platform.Windows/WindowsBrowserCatalog.cs:151-165` が同じ `BrowserDetector` を呼ぶ。mac: `MacBrowserCatalog.cs`(NSWorkspace)。Linux: `LinuxBrowserCatalog.cs`(.desktop 走査) | ◯ / ◯ / ◯ | なし(Windows はコード共有)。MSIX 版ブラウザーは両方とも未対応 | Linux は OS API が無く仕様を自前実装 | Core | 現状維持 | ─ | ─ | FULL_PARITY |
| GAP-02 | 既定ブラウザー状態(http/https・役割・不一致判定) | `Core/Defaults/DefaultBrowserService.cs:13-19`、`DefaultBrowserState.cs`(Status/RoleOf) | `proto/UI/ViewModels/MainViewModel.cs:270-285` が同じ `DefaultBrowserService` を使用。各 OS の `IAssociationQuery` | ◯ / ◯ / ◯ | なし | ─ | Core | 現状維持 | ─ | ─ | FULL_PARITY |
| GAP-03 | 既定ブラウザー切替の要求 | `Core/Settings/SettingsLauncher.cs:79-101`(ディープリンク→トップページ、ポリシー・実行ファイル欠落の判定)。`MainViewModel.cs:232-272` | Win: `WindowsDefaultBrowserSwitcher.cs:58-99` が同じ `SettingsLauncher` をラップ。mac: `MacDefaultBrowserSwitcher.cs:97`(`NSWorkspace setDefaultApplicationAtURL:`、OS 同意)。Linux: `LinuxDefaultBrowserSwitcher.cs`(`xdg-settings`、自前確認ダイアログ) | ◯ / ◯ / ◯ | Win: 「既に既定」時の通知(`Status_AlreadyDefault`)が無い(ボタン無効化で代替)。結果文言の一部が英語固定文字列(`WindowsDefaultBrowserSwitcher.cs:24-38` は技術詳細扱い) | 3 OS で方式が根本的に異なる(Win=設定画面、mac=OS 同意、Linux=即時適用) | Core | Windows は現状でほぼ同等。文言の整理のみ | P2 | R5 | PARTIAL_PARITY |
| GAP-04 | 変更追跡(待機・ポーリング・タイムアウト・部分適用・他アプリへの変更) | `MainViewModel.cs:43-47`(1.5 秒間隔・3 分上限・部分適用 3 秒猶予)、`:275-285 Poll`、`:341-357 Handle`(Applied/Partial/ChangedOther/NoChange)、案内文 `Guide_AppPage/TopPage/Waiting` | `proto/.../MainViewModel.cs:376-417`(2 秒間隔・10 分上限。**Both になった時だけ**検出。部分適用・他アプリへの変更・タイムアウト時の詳細判定は無い)。`:428-481 Describe` は要求直後に 1 回だけ ChangeTracker を評価 | △ / △ / △ | 待機中の「部分適用」「別アプリに変更」「キャンセル」の判定と、待機中ガイダンス(2 行表示)が無い | Win は OS から結果通知が無く監視が必須。mac は OS ダイアログがプロセス外で長時間残る | Core(ChangeTracker)+Logic | WPF の `Poll`/`Handle` ロジックを共有 VM に移し、OS 共通の待機状態機械にする | P0 | R5 | PARTIAL_PARITY |
| GAP-05 | ウィンドウ復帰時の再確認(F04) | `MainViewModel.cs:288-321 OnActivated/OnDeactivated`、コンパクトバーも `DesktopCoordinator.cs:170-171` | absent(`Activated`/`Deactivated` の購読なし。grep 0 件) | × / × / × | 他所で既定が変わっても手動更新まで反映されない。Windows 設定から戻った瞬間の判定も無い | なし(3 OS ともウィンドウのアクティブ化イベントあり) | Logic | `Window.Activated` を VM の `OnActivated` に配線 | P0 | R5 | NOT_IMPLEMENTED |
| GAP-06 | グループ ポリシー検出と表示(ブロック/管理下の警告) | `Core/Settings/PolicyInspector.cs:27-39`。UI: `MainWindow.xaml:165-173`(`Warning_Managed` 帯)、`Error_Blocked`(`MainViewModel.cs:210-217`) | Win: `WindowsCapabilities.cs:229-245` で「ブロック」のみ能力表に反映、切替時は失敗メッセージ。**`AssociationsManaged`(管理下の警告)は未使用**(grep 0 件) | △ / ─ / ─ | 「既定の関連付けが管理されている」警告が出ない。ブロック時の常時表示も無い(能力表のみ) | mac/Linux に同等のポリシー機構なし(MDM は別論点) | Core | 共有 VM に `IsAssociationsManaged`/`IsBlockedByPolicy` を出し、Windows 能力から供給 | P1 | R5 | PARTIAL_PARITY |
| GAP-07 | 「既定のアプリ」設定を開く(トップページ)リンク | `SettingsLauncher.cs:104-114 OpenTopPage`、`MainWindow.xaml:349`(フッター)、各ビュー・設定の詳細ページ | absent | × / × / × | 一覧に無いブラウザーを選ぶ手段・OS 設定への導線が無い | mac: システム設定「デスクトップと Dock」の既定ブラウザー欄への URL スキームは**未確認**。Linux: DE ごとに異なり標準なし | Core(Win) | Win は Core 呼び出しを配線。mac/Linux は代替導線を調査 | P1 | R5(Win)/ R6(mac・Linux) | NOT_IMPLEMENTED |
| GAP-08 | ブラウザー アイコン抽出 | `Services/IconLoader.cs:16-17`(IconPath+IconIndex、失敗時に実行ファイルへフォールバック、128px) | `MainViewModel.cs:278` は `GetIconPng(browser.IconPath)` のみ渡す。Windows 側の正しい経路 `WindowsAppIconProvider.GetBrowserIconPng`(`:66-76`、index+exe フォールバック)は**どこからも呼ばれていない**(grep で確認) | △ / ◯ / ◯ | Windows で **IconIndex が失われ**(Core が既に分離済みの値を渡すため index=0)、exe へのフォールバックも無い。64px 固定 | ─ | Logic(既存メソッドあり) | `IAppIconProvider` に `BrowserInfo` を渡す形へ変更し `GetBrowserIconPng` を使う | P1 | R5 | PARTIAL_PARITY |

### 2.2 メイン ウィンドウ

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-09 | ブラウザー項目(バッジ・ヒント・ツールチップ・健全性・クリックで切替) | `MainWindow.xaml:205-295`(2 列カード、カード全体がボタン)、`BrowserCardViewModel.cs:48-89`(既定/http のみ/https のみ、`Card_Hint*`、詳細ツールチップ、スクリーンリーダー名) | `proto/UI/Views/MainWindow.axaml:63-94`(行+「既定に設定」ボタン、既定/部分バッジ、識別子表示)、`BrowserItemViewModel.cs:62 CanSetDefault` | △ / △ / △ | ヒント文・ツールチップ・`NotInRegisteredApplications` の説明・自動読み上げ名が無い。ProgID/バンドル ID を常時表示(検証用) | ─ | Logic(`BrowserCardViewModel` の文言ロジック) | カード VM の文言プロパティを共有 VM に移植 | P1 | R5 | PARTIAL_PARITY |
| GAP-10 | 現在の既定の表示と不一致警告 | `MainWindow.xaml:135-160`(不一致時は警告色+警告アイコン)、`MainViewModel.cs:140-154`(Consistent/Unrecognized/Mismatch でブラウザー名を優先) | `MainWindow.axaml:20`、`MainViewModel.cs:239-251` | △ / △ / △ | 警告色・アイコンなし。`Unrecognized` に `Current_Consistent` 文言を流用、`Mismatch` はブラウザー表示名ではなく FriendlyAppName/ProgID を表示(WPF と文言がずれる) | ─ | Logic | WPF の `CurrentDefaultText`/`NameOf` をそのまま移植 | P1 | R5 | PARTIAL_PARITY |
| GAP-11 | 状態・案内メッセージ(重大度別の色・読み上げ) | `MainWindow.xaml:176-201`(Info/Success/Warning/Error の背景色、`LiveSetting=Assertive`)、`UiMessage`(`MainViewModel.cs:26-29`、言語切替で再翻訳) | `MainWindow.axaml:55`(単一の緑色テキスト `#0a7`。エラーも緑) | △ / △ / △ | 重大度の区別・待機中ガイダンス・言語切替時の再翻訳(文字列で保持しているため)が無い | ─ | Logic | `UiMessage`(キー+引数)方式を共有 VM に移植 | P1 | R5 | PARTIAL_PARITY |
| GAP-12 | ブラウザーが 0 件のときの表示 | `MainWindow.xaml:299-301 Empty_NoBrowsers` | `MainWindow.axaml:61-62 LabelEmpty` | ◯ / ◯ / ◯ | なし | ─ | ─ | ─ | ─ | ─ | FULL_PARITY |
| GAP-13 | ヘッダー(アプリ アイコン・名称・タグライン・言語・ピン・ツールバー・再読み込み) | `MainWindow.xaml:96-132`、`Controls/HeaderPanel.cs`、BF-07 で言語ごとに幅を実測 | `MainWindow.axaml:18-23`(タイトル「— Avalonia prototype」+ 仕組み説明)。言語・更新・設定・最前面・ツールバーはフッター(`:26-56`) | △ / △ / △ | アプリ アイコン・タグライン・ピン トグル・アイコン ボタンが無い。検証用表示(起動回数・設定パス)が常時出る | ─ | Logic(レイアウト規則) | 製品 UI として再設計(§6) | P1 | R5 | PARTIAL_PARITY |
| GAP-14 | 5 種類の表示(クラシック/リスト/カード/コンパクト/パネル)と再起動なし切替 | `ShellViewModel.cs:60-67,160-197`、`Views/ListViewPage.xaml`/`CardViewPage.xaml`/`CompactViewPage.xaml`/`PanelViewPage.xaml`、`MainWindow.xaml:58-68`(表示メニュー) | absent(単一画面のみ) | × / × / × | 表示切替、ビュー別サイズ、パネル表示(ホーム/ブラウザー/設定/情報) | なし | Logic(ShellViewModel の状態)、XAML は書き直し | まず「1 つの製品既定ビュー」を決め、残りを段階移植(Owner 判断 §8) | P1 | R6 | NOT_IMPLEMENTED |
| GAP-15 | クラシック表示の「表示オプション」折りたたみ(テーマ・バーのサイズ・向き) | `MainWindow.xaml:305-344` | absent | × / × / × | 画面内の表示オプション | なし | Logic | GAP-14 と一緒に判断 | P3 | later | NOT_IMPLEMENTED |
| GAP-16 | ウィンドウ位置・サイズの保存と復元(作業領域内、言語別の幅 BF-07、内容に合わせた高さ、ビュー別サイズ) | `DesktopCoordinator.cs:1044-1183 RestoreMainBounds/SaveMainBounds`、`:1217-1318`、`UserSettings.cs:95-118`(MainBounds 物理 px+MainScale、MainWidthByUser、ViewSizes) | absent(`MainWindow.axaml:7-8` 固定 560×620・`CenterScreen`。保存項目なし) | × / × / × | 毎回中央・固定サイズで開く | Wayland(ネイティブ)はクライアントが位置を決められない(サイズは可) | Logic(`DockLayout.FitInside` 等の純粋関数) | `IWindowPlacement` 相当の境界を UI 層に設け、Win/mac/X11 で位置、Wayland はサイズのみ | P1 | R5 | NOT_IMPLEMENTED |
| GAP-17 | ×で終了せず通知領域に常駐(BF-04)/トレイ モード/最小化 | `DesktopCoordinator.cs:357-389 OnMainClosing/HideToTray`、`MainWindow.xaml:71`(トレイ モード)、`ShellViewModel.cs:116` | absent。`ShutdownMode` 未設定(grep 0 件)=Avalonia 既定の `OnLastWindowClose`。トレイの「表示」は閉じた `MainWindow` に `Show()` するだけ(`App.axaml.cs:451-460`) | × / × / × | メイン ウィンドウを閉じるとアプリが終了しうる(ツールバーが残っていれば継続)。閉じた後にトレイから再表示できるかは**未検証**(閉じたウィンドウの再表示は Avalonia では例外になる可能性) | macOS は「最後のウィンドウを閉じても常駐」が慣習で Dock から再表示する流儀(§8) | Logic | `ShutdownMode=OnExplicitShutdown`+`Closing` をキャンセルして Hide、の WPF と同じ設計に | P0 | R5 | NOT_IMPLEMENTED |
| GAP-18 | メニュー バー(ファイル/表示/設定/ヘルプ) | `MainWindow.xaml:44-81`(再読み込み F5・終了、5 ビュー・ツールバー・トレイ モード、環境設定・ツールバー設定、About) | Win/Linux: `App.axaml.cs:192-215` が 3 項目(再読み込み/ツールバー切替/設定)を **`NativeMenu.SetMenu(this, …)`=Application に**取り付け。`MainWindow.axaml` に `NativeMenuBar` は無い。同ファイル `:81-82` のコメント自身が「Windows/Linux では Application 取り付けのメニューは誰も読まない」と書いている。mac: `Menus/MacApplicationMenu.cs`(About・設定 ⌘,・標準項目)は E2E 確認済み(`r3-r4-outcome.md §6`) | ? / ◯(別形態)/ ? | Win/Linux では**メニューが画面に出ていない疑い**(docs `windows-handover.md:93,174` は「ウィンドウ メニューがある」と主張)。出ていても項目は 3 つのみ(終了・ビュー・About・トレイ モード無し) | mac は画面上部のアプリケーション メニューが正しい形 | Logic(メニュー定義) | Win/Linux は `NativeMenuBar` を MainWindow に置くか通常の `Menu` を使う。実機で表示確認 | P0(確認)/P1(項目) | R5 | NOT_IMPLEMENTED(Windows 実測:メニューは構築されるが表示されない。Linux は未実測) |

### 2.3 通知領域(トレイ)/メニューバー アイコン

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-19 | アイコンの常駐表示 | `DesktopCoordinator.cs:1625-1642 UpdateTray`(常に表示)、`Win32TrayIcon.cs`(Shell_NotifyIcon v4) | `App.axaml.cs:313-361`(Avalonia `TrayIcon`、能力が無ければ作らない) | ◯ / ◯ / △ | Linux は StatusNotifierWatcher が無い環境で出ない(能力表で明示) | GNOME は標準でトレイ無し(GAP-76) | ─ | 現状維持。アイコン画像は WIN-D02 で修正中 | ─ | ─ | PARTIAL_PARITY |
| GAP-20 | 左クリック/Win+B→Enter で使用中の画面を元の位置に復元 | `Win32TrayIcon.cs:256-265 Classify`(NIN_SELECT/NIN_KEYSELECT)、`DesktopCoordinator.cs:398-416 RestoreFromTray`、`:1632-1637`(キーボード起動を区別) | absent(`TrayIcon.Clicked` の購読なし。grep 0 件)。メニュー項目「BrowserFlip」で表示のみ | × / ─ / × | クリックでは何も起きず、右クリック メニュー経由のみ | mac のメニューバー アイコンはクリック=メニュー表示が慣習(左クリック復元は不要) | Logic | Win/Linux で `Clicked` を「復元」に配線、mac はメニューのまま | P0 | R5 | NOT_IMPLEMENTED |
| GAP-21 | メニュー内容(表示/ツールバー/現在の既定/既定の切替サブメニュー/設定/常に手前/終了) | `DesktopCoordinator.cs:1702-1743 BuildMenuModel/BrowserMenuItems/SelectFromMenu`(v0.3 クイック切替、既定にチェック、ポリシー時は無効) | `Menus/StatusAreaMenu.cs:39-61`(BrowserFlip/状態を更新/ツールバー/設定/終了の 5 項目+区切り) | △ / △ / △ | 現在の既定表示、**ブラウザー切替サブメニュー**、最前面トグル(チェック)、既定項目の太字、トグル状態のチェック表示が無い | NativeMenu は 3 OS でチェック・サブメニュー可能(要実機確認) | Logic(メニュー モデルは純粋) | `StatusAreaMenu.Build` に WPF の項目を移植し、メニューを開く度に再生成 | P1 | R5 | PARTIAL_PARITY |
| GAP-22 | ツールチップに現在の既定 | `DesktopCoordinator.cs:1644-1650`(`Tray_Tooltip`) | `App.axaml.cs:346-349`(固定の「BrowserFlip」。セルフテストがツールチップでアイコンを識別するため固定) | × / × / × | 現在の既定が見えない | mac の NSStatusItem はツールチップ表示が控えめ | Logic | セルフテストの識別方法を変えたうえで動的ツールチップに | P2 | R5 | NOT_IMPLEMENTED |
| GAP-23 | Explorer 再起動時の再登録・DPI に合ったアイコン サイズ | `Win32TrayIcon.cs:56,440-455`(TaskbarCreated で再追加)、`:370-391`(DPI 別の小アイコン) | Avalonia 本体の `TrayIcon` 実装に依存(本リポジトリにコード無し)。アイコンは 64px PNG 固定 | ? / ─ / ? | Avalonia が TaskbarCreated を処理するかは本調査で未確認 | ─ | ─ | Windows 実機で Explorer 再起動試験 | P1 | R5 | NOT_VERIFIED |
| GAP-24 | バルーン/トースト通知(既定の変化通知など) | **未実装**(grep 0 件。`requirements.md §4` Phase 2「起動時チェック(既定ブラウザーの変化を通知)」) | absent | × / × / × | WPF にも無い(継承対象ではない) | 3 OS で通知 API が別(Win: トースト/AUMID、mac: UNUserNotificationCenter+署名、Linux: org.freedesktop.Notifications) | × | 製品として要るかを判断 | P3 | Owner | OWNER_DECISION_REQUIRED |

### 2.4 常に手前に表示/全画面検出

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-25 | 常に手前に表示(ピン UI、メイン・バー・ダイアログ共通、保存) | `ShellViewModel.cs:212-231`、`DesktopCoordinator.cs:657-660,1422`、ピン トグル `MainWindow.xaml:116`/`CompactBarWindow.xaml:87`、メニュー `:1712` | `MainViewModel.cs:179-195`(保存・能力で無効化)、`MainWindow.axaml.cs:149-177`(メイン ウィンドウのみ反映)。ツールバーは `FloatingToolbar.axaml:8` で**常に Topmost=True 固定** | △ / △ / △(Wayland ⛔) | ピン型トグル UI、ツールバーへの設定反映、設定・About ウィンドウへの反映、メニューのチェック表示が無い | ネイティブ Wayland は不可(GAP-75)。XWayland は**実行時未検証**(`LinuxCapabilities.cs:148-155` のコメント) | Logic | 1 つの `EffectiveTopmost` を全ウィンドウへ適用 | P1 | R5 | PARTIAL_PARITY |
| GAP-26 | 全画面アプリ/プレゼン中は最前面を一時解除 | `Win32MonitorService.cs:93-97`(`SHQueryUserNotificationState`)、`DesktopCoordinator.cs:108-109,722-731`、`ShellViewModel.cs:219` | absent | × / × / × | 全画面の動画やスライドの上にツールバーが残る | Win は既存 P/Invoke を流用可。mac は他アプリの全画面判定に公開 API が乏しく**代替方式の調査が必要**。X11 は `_NET_WM_STATE_FULLSCREEN` の調査が必要。Wayland は不可 | Logic+Win32 コード | `IFullScreenDetector` を新設し Win から実装 | P2 | R6 | NOT_IMPLEMENTED |

### 2.5 フローティング ツールバー(WPF の CompactBarWindow)

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-27 | ブラウザー ボタンで既定を切替(既定の強調・チェック バッジ・ツールチップ) | `CompactBarWindow.xaml:111-174`(ブラウザー一覧、`SelectBrowserCommand`、詳細ツールチップ) | absent。`FloatingToolbar.axaml:13-33` は「ドラッグ ハンドル・現在の既定テキスト・更新ボタン」のみ | × / × / × | **ツールバーの主目的(ワンクリック切替)が無い** | なし | Logic | バー用 VM(WPF の `DesktopContext`)を共有化してボタン列を実装 | P0 | R5 | NOT_IMPLEMENTED |
| GAP-28 | ツールバーの基本表示とボタン(ホーム=通常画面へ、ピン、表示オプション) | `CompactBarWindow.xaml:75-106`(六点グリップ・ホーム・ピン・オプション)、`ShellViewModel.cs:82-101` | `FloatingToolbar.axaml`(六点グリップ・更新のみ)、表示切替は設定/メニューのチェック(`App.axaml.cs:527-546`) | △ / △ / △(Wayland ⛔) | ホーム・ピン・オプション ボタンが無い。WPF はツールバーとメイン画面が排他(モード切替)、Avalonia は併存 | Wayland は能力で無効化(`App.axaml.cs:537`) | Logic | モード(通常/コンパクト)の概念を採るか Owner 判断の上で移植 | P1 | R5 | PARTIAL_PARITY |
| GAP-29 | ドラッグ移動・位置保存・画面外補正・モニター記憶 | `CompactBarWindow`(DragMove)、`DesktopCoordinator.cs:739-1043`(物理 px 配置、DPI 跨ぎ、`OnDisplayChanged` で作業領域内へ)、`UserSettings.cs`(CompactBounds, DockMonitor) | `FloatingToolbar.axaml.cs:35-77`(BeginMoveDrag、離した時に PixelPoint を保存・復元)。範囲検証・モニター記憶なし | △ / △ / △(Wayland ⛔) | 切断したモニター上の座標に復元され画面外になりうる。既定位置 (120,120) 固定 | Wayland ネイティブは位置指定不可 | Logic(`DockLayout`、`FitInside`) | 画面一覧(`Screens`)で作業領域内へ補正 | P1 | R5 | PARTIAL_PARITY |
| GAP-30 | 画面端ドッキング(4 辺)・24 DIP スナップ・ドラッグ中プレビュー・辺に応じた縦横自動切替 | `Desktop/DockLayout.cs:93-123 SnapEdge`、`DesktopCoordinator.cs:890-1025`、`DockPreviewWindow.cs` | absent | × / × / ×(Wayland ⛔) | ドッキング一式 | Win/mac/X11 は実装可能(作業領域 API: Avalonia `Screens.WorkingArea`)。**ネイティブ Wayland は位置指定不可で原理的に不可** | Logic(DockLayout は純粋関数でそのまま移植可) | DockLayout を共有層へ移し、Avalonia の `Screens` で供給 | P1 | R6 | NOT_IMPLEMENTED |
| GAP-31 | 自動表示/非表示(450ms 後にフェードで収納、3〜5px の帯、100ms 滞在で展開、抑止条件、アニメ設定尊重) | `Desktop/AutoHideController.cs:36-37`(状態機械)、`DesktopCoordinator.cs:1427-1621`、`CompactBarWindow.xaml.cs:153-210`(フェード、`ClientAreaAnimation`) | absent | × / × / ×(Wayland ⛔) | 自動非表示一式 | グローバル カーソル位置の取得が必要: Win `GetCursorPos`、mac `NSEvent.mouseLocation`、X11 `XQueryPointer`。Wayland は他ウィンドウ上のカーソル取得不可 | Logic(AutoHideController は純粋な状態機械) | `ICursorService` を境界に追加して移植 | P1 | R6 | NOT_IMPLEMENTED |
| GAP-32 | 向き(横/縦)とサイズ(小/中) | `ShellViewModel.cs:277-338`(厚さ 44/52・48/56 DIP、ボタン 36/44、アイコン 24/28) | absent(`FloatingToolbar.axaml:7` 幅 300×高さ 52 固定) | × / × / × | 設定・縦型レイアウト | なし | Logic | GAP-27 と同時 | P2 | R6 | NOT_IMPLEMENTED |
| GAP-33 | ツールバーの右クリック メニュー(アプリケーション キー/Shift+F10) | `CompactBarWindow.xaml.cs:223`、`DesktopCoordinator.cs:1652-1699`(トレイと同じメニュー モデル) | absent | × / × / × | | なし | Logic(BuildMenuModel 共有) | ContextMenu を同じ定義から生成 | P2 | R6 | NOT_IMPLEMENTED |
| GAP-34 | 通常画面をタイトルバーで画面端に押し当てて離すとドッキング(BF-01) | `DesktopCoordinator.cs:470-585`、`MainWindowMoveTracker.cs`、`MainWindow.xaml.cs:296-297,449-472`(WM_MOVING/EXITSIZEMOVE) | absent | × / × / ×(Wayland ⛔) | | Win は既存 WndProc。mac/X11 はウィンドウ移動ループ中のカーソル取得方式が異なり**要調査** | Logic(判定は純粋) | GAP-30 完了後 | P3 | later | NOT_IMPLEMENTED |
| GAP-35 | ブラウザー多数時のスクロールと寸法再計算(BF-05) | `CompactBarWindow.xaml.cs:41-58,77-114`、`DesktopCoordinator.cs:1528-1570` | absent(ボタン列が無いため) | × / × / × | GAP-27 に付随 | なし | Logic | GAP-27 と同時 | P2 | R6 | NOT_IMPLEMENTED |
| GAP-36 | 通常画面⇔ツールバーの切替規則(BF-03 中央に浮かせる、エラー時に通常画面へ戻す、Alt+F4 で収納/通知領域のみ、閉じるボタン無し) | `DesktopCoordinator.cs:441-467 EnterCompactNearMain`、`:693-708`(エラー時に通常画面へ)、`:586-623 OnBarClosing/CloseBar` | absent(ツールバーは独立した補助ウィンドウ。Alt+F4 で閉じると `Closed` で位置だけ保存、設定値は ON のまま) | × / × / × | モード遷移規則、エラー時の自動復帰 | なし | Logic | GAP-28 の Owner 判断後に移植 | P1 | R6 | NOT_IMPLEMENTED |
| GAP-37 | ツールバー外観(テーマ追随)と透明度 | テーマ ブラシで描画(Light/Dark/HC)、透明度は収納時のフェードのみで**ユーザー設定は無い**(grep 確認) | `FloatingToolbar.axaml:9-10` 背景 `#F2202020` 固定・文字白固定・`AcrylicBlur` | △ / △ / △ | テーマ非追随(ライト テーマでも暗色)。透明度設定はどちらにも無い | Acrylic/Mica の可否は OS・バージョン依存 | ─ | テーマ リソース化。透明度設定は新機能として Owner 判断 | P2 | R6 | PARTIAL_PARITY |

### 2.6 設定画面・永続化

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-38 | 設定ウィンドウの構成と挙動(5 ページのナビゲーション、即時反映、キャンセルで元に戻す、Esc で閉じる、1 つだけ、指定ページを開く、最も高いページに合わせた高さ) | `SettingsWindow.xaml:68-207`、`SettingsWindow.xaml.cs:35-42,49-64,71-103,112-134`、`DesktopCoordinator.cs:1330-1378` | `Views/SettingsWindow.axaml:1-83`(1 ページ:全般/外観/能力表/設定ファイル)、`SettingsViewModel.cs`(即時反映)、単一インスタンス `App.axaml.cs:268-311` | △ / △ / △ | ページ分割、キャンセル(元に戻す)、Esc、ページ指定オープンが無い | なし | Logic(Snapshot/Revert) | 製品の設定画面として再設計(§6) | P1 | R5 | PARTIAL_PARITY |
| GAP-39 | 設定: 表示言語の選択 | `MainViewModel.cs:88-95`(「自動」+ English/日本語/简体中文 の自称)、ヘッダーと設定の 2 か所 | `ViewModels/LanguageChoice.cs:26`(**言語コード `en`/`ja`/`zh-CN` を表示**)、メイン画面と設定の 2 か所 | △ / △ / △ | 自称表示(endonym)ではない(`r5-candidates.md §3` でも既知) | ─ | Logic | WPF の `LanguageOption` 表示名を移植 | P2 | R5 | PARTIAL_PARITY |
| GAP-40 | 設定: テーマ(システム/ライト/ダーク) | `ShellViewModel.cs:259-275`、`ThemeManager.cs:19-47`、設定の外観ページ・クラシック表示オプション | absent(`App.axaml:4 RequestedThemeVariant="Default"` で OS 追随のみ) | × / × / × | ユーザーによるテーマ固定 | なし | Logic | `RequestedThemeVariant` を設定から切替 | P1 | R5 | NOT_IMPLEMENTED |
| GAP-41 | 設定: フローティング ツールバー ページ(サイズ・向き・ドッキングの説明・「表示」ボタン) | `SettingsWindow.xaml:117-154` | `SettingsWindow.axaml:51-56`(表示 ON/OFF チェックのみ、不可時は理由表示) | △ / △ / △(Wayland ⛔) | サイズ・向き・ドッキングの説明 | Wayland は能力で無効 | Logic | GAP-30〜32 と同時 | P2 | R6 | PARTIAL_PARITY |
| GAP-42 | 設定: 起動ページ(「前回の画面で起動」「単一インスタンス」「自動起動は未対応」の説明) | `SettingsWindow.xaml:157-170`、`Strings.resx` `Settings_StartupLast/Single/NoAutostart` | absent | × / × / × | 説明ページ(自動起動を実装するならここが設定場所) | ─ | 文字列は共有済み | GAP-47・GAP-50 の結論に合わせて実装 | P2 | R5 | NOT_IMPLEMENTED |
| GAP-43 | 設定: 詳細ページ(再読み込み、既定のアプリを開く、管理下の警告、設定ファイルの場所) | `SettingsWindow.xaml:173-207`、`SettingsWindow.xaml.cs:31` | `SettingsWindow.axaml:20-21`(設定ファイルの場所)。能力表(`:59-77`)は Avalonia 独自 | △ / △ / △ | 再読み込み・既定のアプリ・管理下警告が無い | ─ | Core | GAP-06/07 と同時 | P2 | R5 | PARTIAL_PARITY |
| GAP-44 | 設定の永続化(項目・フィールド単位の検証・一時ファイル経由の置換) | `UserSettings.cs:54-55`(`%LOCALAPPDATA%\BrowserFlip\settings.json`)、`:123-141 Load`(フィールド単位で不正値のみ既定へ)、`:143-161 Save`(.tmp→Move)、16 項目(`:163-181`) | `Platform/JsonSettingsStore.cs:33-87`(.tmp→Move、破損時は**全項目**既定)、`PrototypeSettings.cs`(Language/Topmost/ShowFloatingToolbar/ToolbarX/Y/LaunchCount の 6 項目) | △ / △ / △ | テーマ・モード・ドッキング各種・バー寸法/向き・ウィンドウ位置/倍率・ビュー・ビュー別サイズが無い。1 項目の破損で全設定が消える | ─ | Logic(`UserSettings.Apply` の検証規則は WPF 非依存に近い) | `UserSettings` を共有層へ移し(WPF 型の参照を除去)、OS 別パスだけ差し替え | P0 | R5 | PARTIAL_PARITY |
| GAP-45 | 設定ファイルの場所と WPF からの移行 | `%LOCALAPPDATA%\BrowserFlip\settings.json`(ローカル) | `%APPDATA%\BrowserFlip\prototype-settings.json`(**ローミング**、別ファイル名)、mac `~/Library/Application Support`、Linux `~/.config`(`JsonSettingsStore.cs:33-42`) | × / ─ / ─ | 既存 WPF ユーザーの設定が引き継がれない。Local と Roaming のどちらにするか未決 | ─ | Logic | 置き場所を決め、初回起動時に WPF 設定を読み込む移行処理 | P1 | Owner | OWNER_DECISION_REQUIRED |
| GAP-46 | 別の設定ファイルを使う起動引数 | `App.xaml.cs:27-29`(`--settings <path>`) | `Program.cs:34-56`(`--settings-path`、値が無ければ終了コード 2 で拒否) | △ / △ / △ | 名前が違う(WPF 利用者のスクリプト互換が無い)。単一インスタンスとの連動なし | ─ | ─ | 両方の名前を受け付けるか決める | P3 | R5 | PARTIAL_PARITY |

### 2.7 起動・終了・OS 統合

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-47 | 単一インスタンス(2 回目の起動で実行中のものを前面へ、設定ファイル単位) | `Services/SingleInstance.cs:31-75`(`Local\` 名前付き Mutex+EventWaitHandle、`AllowSetForegroundWindow`)、`App.xaml.cs:31-37,58` | absent(grep 0 件) | × / △ / × | 二重起動でトレイ アイコンが 2 つになる | mac は `.app` を LaunchServices 経由で開けば OS が既存プロセスを前面化(バイナリ直接起動は対象外)。Linux は Mutex 相当が無く、ロック ファイル/UNIX ソケット/D-Bus 名で代替 | Logic(Win は Mutex 方式をそのまま) | `ISingleInstance` を境界に: Win=Mutex、Linux=ソケット or D-Bus、mac=LaunchServices+保険でロック | P0 | R5 | NOT_IMPLEMENTED |
| GAP-48 | 起動時に前回の画面(通常/コンパクト・ビュー・位置)で開く | `DesktopCoordinator.cs:226-235 Start`、`Settings_StartupLast` | `App.axaml.cs:103-133,527-546`(常にメイン ウィンドウ+設定 ON ならツールバー) | △ / △ / △ | 「ツールバーだけ/トレイだけで起動」が無い | ─ | Logic | GAP-17/36 と同時 | P1 | R5 | PARTIAL_PARITY |
| GAP-49 | 終了処理(明示的な終了、サインアウト/シャットダウンで位置保存・トレイ解放) | `DesktopCoordinator.cs:238-256 Exit`、`:187`(`SessionEnding`)、`App.xaml.cs:63-73 OnExit` | トレイ「終了」→ `desktop.Shutdown()`(`App.axaml.cs:335`)。設定は変更の都度保存。ツールバー位置は `Closed` で保存。セッション終了フックなし | △ / △ / △ | セッション終了時の保存は「都度保存」で概ね代替されるが、メイン ウィンドウ位置は元々保存していない(GAP-16) | mac の「⌘Q/ログアウト」、Linux のセッション終了は Avalonia の `ShutdownRequested` で受けられる(未使用) | Logic | `ShutdownRequested` で保存を確実化 | P2 | R5 | PARTIAL_PARITY |
| GAP-50 | ログイン時の自動起動 | **未実装**(`Settings_StartupNoAutostart`「このバージョンでは利用できません」、`backlog.md §5` 対象外) | absent | × / × / × | WPF にも無い | Win: HKCU\Run または MSIX StartupTask(配布形態に依存)。mac: `SMAppService`(macOS 13+、署名が実質必須)。Linux: `~/.config/autostart/*.desktop` | × | 配布形態(インストーラー有無・署名)と一緒に判断 | P2 | Owner | OWNER_DECISION_REQUIRED |
| GAP-51 | グローバル ホットキー | **未実装**(grep 0 件、`requirements.md §4` Phase 2) | absent(mac の ⌘, はアプリ内メニューのショートカット) | × / × / × | WPF にも無い | Win: `RegisterHotKey`。mac: Carbon `RegisterEventHotKey` 等(アクセシビリティ権限不要な方式の確認が必要)。X11: `XGrabKey`。**Wayland はアプリ単独では不可**(portal の GlobalShortcuts は DE 依存) | × | 要否を判断 | P3 | Owner | OWNER_DECISION_REQUIRED |
| GAP-52 | プロトコル ハンドラー/ファイル関連付け/ジャンプ リスト/Dock メニュー | **すべて未実装**(grep 0 件) | absent | × / × / × | WPF にも無い。BrowserFlip を http ハンドラーとして登録する(「ブラウザー選択アプリ」化)は製品の性格を変える | 各 OS で登録方式が別。Windows で自身を既定ブラウザー候補として登録するには登録情報の書き込みが必要で、現行の安全方針(レジストリ書き込みなし)と衝突 | × | 製品方針として判断 | P3 | Owner | OWNER_DECISION_REQUIRED |
| GAP-53 | 管理者権限不要(asInvoker)・マニフェスト(PerMonitorV2、longPath、対応 OS) | `app.manifest:9`(asInvoker)、`:24`(PerMonitorV2)、`:25`(longPathAware)、`:17`(Win10/11) | `Prototype.Desktop.csproj` で `<ApplicationManifest />`(空)。SDK 既定のマニフェストと Avalonia の実行時 DPI 設定に依存 | ? / ─ / ─ | 実行時の昇格有無・DPI 認識モード・長いパスの扱いはコードからは確定できない | ─ | WPF の app.manifest を流用可 | 製品版で app.manifest を明示 | P1 | R5 | NOT_VERIFIED |

### 2.8 多言語・テーマ・表示

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-54 | 3 言語(en/ja/zh-CN)と実行中の切替 | `Localization/Loc.cs:44-72`(OS の UI 言語に追従、実行中切替で全バインド更新)、`Strings*.resx` 各 122 キー | `Localization/Strings.cs:27,35-64`(WPF の resx をリンク参照+独自 27 キー)、`MainViewModel.cs:151-177`、メニューの再ラベル `App.axaml.cs:467-504` | △ / △ / △ | 仕組みは同等。ただし画面に英語固定文字列が残る(タイトル「— Avalonia prototype」`MainViewModel.cs:68`、`launch #` `MainWindow.axaml:52`、ツールバー タイトル、Windows 切替の技術詳細文) | ─ | resx 共有済み | 検証用表示の撤去と同時に解消 | P2 | R5 | PARTIAL_PARITY |
| GAP-55 | 言語別フォント(日本語/中国語の字形) | `Loc.cs:75-80`(ja: Yu Gothic UI/Meiryo UI、zh: Microsoft YaHei UI) | absent(`Program.cs:103 WithInterFont()` のみ)。Linux の CJK フォント同梱は既知欠陥(`docs/known-defect-font-bundling.md`) | × / ? / × | 漢字の地域字形が言語に合わない可能性、Linux で CJK 豆腐の可能性 | Linux はシステム フォントが環境依存(同梱が必要) | Logic(フォント スタック表) | Avalonia の `FontManagerOptions`/`FontFamily` で言語別フォールバックを設定、Linux は同梱 | P1 | R5 | NOT_IMPLEMENTED |
| GAP-56 | OS のライト/ダークへの追随 | `ThemeManager.cs:36,141-142`(`AppsUseLightTheme`、`UserPreferenceChanged` で即時切替) | `App.axaml:4,7`(`FluentTheme`+`Default`=OS 追随)。ただし `MainWindow.axaml:55,68,75,79` 等に色の直書き | △ / △ / △ | 直書き色はテーマに追随しない | ─ | ─ | 色をテーマ リソース化 | P2 | R5 | PARTIAL_PARITY |
| GAP-57 | ハイコントラスト テーマ | `ThemeManager.cs:78,85`、`Themes/HighContrast.xaml` | absent | × / × / × | 高コントラスト時にシステム色を使わない | Avalonia は高コントラスト用テーマを標準で持たない。OS の設定値取得は Avalonia `PlatformSettings` で可能か**要確認** | WPF の HighContrast.xaml の色対応表 | HC 用リソース ディクショナリを作成 | P1 | R6 | NOT_IMPLEMENTED |
| GAP-58 | タイトルバーのダーク化 | `ThemeManager.cs:61-74`(`DWMWA_USE_IMMERSIVE_DARK_MODE`) | 本リポジトリにコード無し(Avalonia 本体の挙動に依存) | ? / ─ / ? | Windows で暗い画面に明るいタイトルバーが出るかは未確認 | mac は OS が自動。Linux は WM 依存 | Win32 コード流用可 | 実機確認、必要なら DWM 呼び出しを Windows アダプターに | P2 | R5 | NOT_VERIFIED |
| GAP-59 | 高 DPI・複数モニター・表示構成変更後の再配置(画面外に消えない) | `app.manifest:24`、`DesktopCoordinator.cs:1027-1043 OnDisplayChanged`、`Win32MonitorService.cs`(WM_DISPLAYCHANGE 等)、`:819-871`(DPI 跨ぎ) | absent(DPI の描画スケーリングは Avalonia 本体任せ、表示変更への対応コード無し) | × / × / × | モニター切断・解像度変更後にツールバー/ウィンドウが画面外に残りうる | Wayland は位置を持たない | Logic(`FitInside`、DockLayout) | Avalonia `Screens.Changed` で作業領域内へ補正 | P1 | R5 | NOT_IMPLEMENTED |
| GAP-60 | アクセシビリティ(読み上げ名、ライブ リージョン、状態の色以外での表示) | `requirements.md §3`(全操作要素に `AutomationProperties.Name`)、`MainWindow.xaml:111,123,129,136,176`、`BrowserCardViewModel.cs:89 AutomationName` | absent(`AutomationProperties` grep 0 件。ツールバー更新ボタンは記号「↻」のみ) | × / × / × | スクリーンリーダー対応が要件未達 | 3 OS とも Avalonia の自動化ピア経由で対応可能(UIA / NSAccessibility / AT-SPI は Avalonia の対応度が OS で差あり、**要確認**) | Logic(読み上げ文言は VM にある) | 全操作要素に名前を付け、状態領域にライブ設定 | P1 | R5 | NOT_IMPLEMENTED |
| GAP-61 | キーボード操作(F5、Tab 移動、Enter/Space、Shift+F10、Esc、Win+B) | `MainWindow.xaml:18`(F5)、`SettingsWindow.xaml.cs:35-42`(Esc)、`CompactBarWindow.xaml.cs:223`、`Win32TrayIcon`(NIN_KEYSELECT)、`user-guide.ja.md §9` | 標準の Tab/Enter のみ。mac は ⌘,(設定)・⌘⌥H(`MacApplicationMenu.cs:127,170`) | △ / △ / △ | F5・Esc・Shift+F10・トレイのキーボード起動が無い | mac は ⌘R/⌘W など mac 流儀に合わせる必要 | ─ | OS 別のキー割り当て表を作って実装 | P2 | R5 | PARTIAL_PARITY |

### 2.9 アイコン・About・エラー・ログ・配布

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-62 | アプリ アイコン(EXE・ウィンドウ・タスクバー)— **WIN-D01** | `BrowserFlip.App.csproj`(`ApplicationIcon`) | 別途修正中 | ? / ◯(icns、`macos/Info.plist`)/ ? | 修正中のため本調査対象外 | ─ | assets 共有 | WIN-D01 の修正に従う | P0 | R5(進行中) | NOT_VERIFIED |
| GAP-63 | 通知領域アイコン画像 — **WIN-D02** | `Win32TrayIcon.cs:337-357,393-411`(EXE から DPI 別に抽出) | 別途修正中(`App.axaml.cs:436-449` は 64px PNG) | ? / ? / ? | 同上 | ─ | assets 共有 | WIN-D02 の修正に従う | P0 | R5(進行中) | NOT_VERIFIED |
| GAP-64 | ブラウザー一覧のスクロール(6 ブラウザー)— **WIN-D03** | 各ビューの ScrollViewer | 別途修正中 | ? / ? / ? | 同上 | ─ | ─ | WIN-D03 の修正に従う | P0 | R5(進行中) | NOT_VERIFIED |
| GAP-65 | About 画面(名称・版・コミット・著作権・ライセンス・第三者表示・プロジェクト ページを開く) | `AboutWindow.xaml.cs`、`Views/AboutContent.xaml.cs:15,27-42,44-54`(リンクをクリックで既定ブラウザーで開く)、ヘルプ メニューとパネル表示から到達 | `ViewModels/AboutViewModel.cs:30-62`、`Views/AboutWindow.axaml`。到達経路は **macOS のアプリケーション メニューのみ**(`App.axaml.cs:85-88,234-265`)。URL は `SelectableTextBlock`(クリックで開かない) | × / ◯ / × | Windows/Linux から About を開けない。リンクを開けない | ─ | Logic(版表示の整形) | Win/Linux のメニュー(GAP-18)に追加、`Launcher` でリンクを開く | P2 | R5 | PARTIAL_PARITY |
| GAP-66 | 配布物へのライセンス・第三者表示の同梱 | `.github/workflows/release.yml`(zip に LICENSE.txt・THIRD-PARTY-NOTICES.txt・licenses/)、`scripts/Write-ThirdPartyNotices.ps1` | Avalonia 版の配布物に対する同等処理なし(mac `bundle.sh`、Linux `make-appimage.sh` に第三者表示生成の記述は本調査で未確認) | × / ? / ? | Avalonia・SkiaSharp・HarfBuzz 等の表示が必要になる | ─ | スクリプト流用 | 許可リスト・通知生成を Avalonia 依存に拡張 | P1 | R6 | NOT_IMPLEMENTED |
| GAP-67 | エラー処理(Settings を開けない・実行ファイル欠落・ポリシー → 画面で説明、コンパクト中は通常画面に戻して説明) | `MainViewModel.cs:243-254`、`DesktopCoordinator.cs:700-707,1731-1743` | `MainViewModel.cs:428-485 Describe`(OS の技術詳細を「詳細」として添付、未確定と失敗を区別)。表示は単色テキストのみ | △ / △ / △ | エラーの視認性(GAP-11)、ツールバー/トレイからの操作失敗時にメイン画面を出す処理が無い。未確定状態の扱いは Avalonia の方が精緻 | ─ | Logic | 両者の長所を統合 | P1 | R5 | PARTIAL_PARITY |
| GAP-68 | ログ出力・クラッシュ報告 | **未実装**(ログ・未処理例外ハンドラーとも grep 0 件) | Avalonia 内部ログを `LogToTrace()`(`Program.cs:104`)、自己診断はコンソール出力のみ | × / × / × | WPF にも無い。3 OS のサポートには最低限のローカル ログが望ましい | 保存場所は OS ごと(Win `%LOCALAPPDATA%`、mac `~/Library/Logs`、Linux `$XDG_STATE_HOME`) | × | 「ネットワーク送信なし」の前提でローカル ログの要否を判断 | P2 | Owner | OWNER_DECISION_REQUIRED |
| GAP-69 | 更新確認 | **未実装**(`requirements.md §3` で「ネットワーク アクセスなし」、§4 Phase 2) | absent | × / × / × | WPF にも無い | 方針(ネットワーク無し)と衝突 | × | 要否・方式(手動確認リンクのみ等)を判断 | P3 | Owner | OWNER_DECISION_REQUIRED |
| GAP-70 | 配布パッケージ | Win x64/arm64 自己完結 zip+SHA256+Sigstore 来歴(`release.yml:42-144`) | Win: **パイプラインなし**。mac: `.app`/dmg(アドホック署名)。Linux: AppImage 未完(`r3-r4-outcome.md §7-6`)、x64 なし | × / △ / △ | Windows 版 Avalonia の配布手段が無い | ─ | release.yml 流用 | 統合 release ワークフロー(3 OS)を新設 | P1 | R6 | PARTIAL_PARITY |
| GAP-71 | コード署名・公証 | なし(来歴証明のみ、`CHANGELOG.md` 0.2.0) | mac はアドホック署名のみ(Apple Developer Program 加入保留) | × / △ / ─ | 正式署名なし | mac は公証なしだと Gatekeeper 警告、`SMAppService` 等にも影響。Win は SmartScreen | × | 費用・体制を判断 | P1 | Owner | OWNER_DECISION_REQUIRED |
| GAP-72 | 検証用表示(「Avalonia prototype」表記・起動回数・設定パス常時表示・ProgID 表示)の整理 | ─(製品に無い) | `MainViewModel.cs:68`、`MainWindow.axaml:46-54,84`、`SettingsViewModel`(能力表) | ─ | 製品 UI に残すか、詳細ページへ移すか(`r5-candidates.md §2`) | ─ | ─ | 製品 UI 再設計で決定 | P1 | Owner | OWNER_DECISION_REQUIRED |
| GAP-73 | 「本体に第三者の実行時依存を持たない」要件 | `requirements.md §3`、`unified-architecture.md §5`(製品依存ゼロ) | Avalonia・SkiaSharp・HarfBuzz・Tmds.DBus 等に依存 | ─ | 統合版の採用はこの要件の改定を意味する | ─ | ─ | 要件の改定と依存監査(ライセンス許可リスト)を Owner が承認 | P0(判断) | Owner | OWNER_DECISION_REQUIRED |

### 2.10 OS 固有の代替・制約(行として管理するもの)

| ID | 機能 | WPF v0.3.0(根拠) | Avalonia(根拠) | Win / mac / Linux | ギャップ | OS 制約 | 再利用 | 移行方針 | 優先 | 時期 | 分類 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| GAP-74 | Linux での既定変更前の確認ダイアログ | ─(Windows は OS の設定画面で確認) | `Program.cs:158-178`、`LinuxDefaultBrowserSwitcher.cs`(確認なしでは実行しない)、`MainViewModel.cs:302-317`、`Views/ConfirmationDialog.axaml` | ─ / ─ / ◯ | 実装済み | `xdg-settings` は即時・無確認で変更するため、アプリ側の確認が必須 | ─ | 現状維持(文言の製品化のみ) | ─ | ─ | ALTERNATIVE_REQUIRED |
| GAP-75 | ネイティブ Wayland でのウィンドウ位置指定・最前面 | ─ | `LinuxCapabilities.cs:156-172`(Unsupported として UI を無効化し理由を表示) | ─ / ─ / ⛔ | ツールバー・ドッキング・自動非表示・位置復元・最前面が使えない | xdg-shell はクライアントによる絶対位置指定と常時最前面を提供しない(プロトコル仕様)。XWayland で回避できる可能性はあるが**実行時未検証** | ─ | 能力モデルで明示(実装済み)。XWayland 強制起動の可否は Owner 判断 | ─ | R6(XWayland 検証) | PLATFORM_LIMITATION |
| GAP-76 | GNOME での通知領域アイコン | ─ | `LinuxCapabilities.cs` `DetectTray`(StatusNotifierWatcher が無い GNOME は Unavailable) | ─ / ─ / ⛔(GNOME) | 拡張機能なしの GNOME にはトレイが無い | GNOME Shell は標準でトレイを持たない(AppIndicator 拡張が必要) | ─ | トレイが無い環境での常駐形態(メイン ウィンドウを閉じたら終了等)を決める | P2 | Owner | PLATFORM_LIMITATION |
| GAP-77 | macOS の常駐形態(Dock アイコンの有無、メニューバー専用アプリ化、ウィンドウを閉じても常駐) | ─ | `macos/Info.plist`(`LSUIElement` なし=Dock に出る)、アプリケーション メニューは実装済み | ─ / ? / ─ | WPF の「×で通知領域のみ」に相当する mac 流儀が未定 | mac は「メニューバー専用(LSUIElement)」と「通常アプリ+Dock」が選択肢。前者は Dock・⌘Tab に出ない | ─ | 製品像に合わせて選択 | P1 | Owner | OWNER_DECISION_REQUIRED |

---

## 3. 未移行機能一覧

`NOT_IMPLEMENTED`(25 件)と、`PARTIAL_PARITY` のうち実質的な欠落が大きいものを、利用者への影響順にまとめる。

### 3.1 Windows で WPF を置き換えるのに不可欠(P0)

| ID | 内容 | 影響 |
|---|---|---|
| GAP-17 | ×で通知領域に常駐(BF-04)/トレイ モード | 現状は閉じると終了しうる。WPF 利用者には挙動の退行 |
| GAP-20 | トレイの左クリック/キーボードで復元 | 一番よく使う操作が効かない |
| GAP-47 | 単一インスタンス | 二重起動でアイコン 2 個・設定の競合 |
| GAP-27 | ツールバーのブラウザー ボタンで切替 | ツールバーの存在意義そのもの |
| GAP-04 / GAP-05 | 変更追跡の完全版と復帰時の再確認 | 「切り替わったか」の表示が WPF より不正確 |
| GAP-44 | 設定項目の不足と全消去型の破損処理 | 他の機能を移植する受け皿 |
| GAP-18 | Windows/Linux のメニュー バー(Windows で表示されないことを実測。Linux 未実測) | 導線の欠落。Windows の設定導線はボタンと通知領域の 2 経路 |
| GAP-62〜64 | WIN-D01/02/03 | 修正済み・Owner 受入済み(r3-r4-outcome.md §11) |

### 3.2 機能パリティに必要(P1)

GAP-06(管理下の警告)、GAP-07(既定のアプリを開く)、GAP-08(アイコン index)、GAP-09〜11(項目・状態・メッセージの表示品質)、GAP-13(ヘッダー)、GAP-14(5 ビュー)、GAP-16(ウィンドウ位置)、GAP-21(トレイの切替サブメニュー)、GAP-25(最前面の全面適用)、GAP-28/29/36(ツールバーの基本ボタン・位置・遷移規則)、GAP-30/31(ドッキング・自動非表示)、GAP-38(設定画面の構成)、GAP-40(テーマ選択)、GAP-48(起動時の面復元)、GAP-55(言語別フォント)、GAP-57(ハイコントラスト)、GAP-59(複数モニター)、GAP-60(アクセシビリティ)、GAP-67(エラー処理)、GAP-70(配布)。

### 3.3 余裕があれば(P2/P3)

GAP-15、GAP-22、GAP-26、GAP-32〜35、GAP-37、GAP-39、GAP-41〜43、GAP-46、GAP-49、GAP-54、GAP-56、GAP-58、GAP-61、GAP-65。

---

## 4. OS 固有制約一覧

「OS の仕様で不可能」と「単に未実装」を区別する。

| 項目 | Windows | macOS | Linux X11 | Linux Wayland(ネイティブ) | 区分 |
|---|---|---|---|---|---|
| 既定ブラウザーの変更 | 設定アプリでユーザーが確定(UserChoice は書かない) | OS が同意ダイアログを出す(プロセス外で長時間残る) | `xdg-settings` で即時・無確認 → アプリ側確認が必須 | 同左 | **方式の違い**(GAP-03/74。実装済み) |
| ウィンドウ位置の指定・復元 | 可 | 可 | 可 | **不可**(xdg-shell) | Wayland のみ PLATFORM_LIMITATION(GAP-75)。他は未実装(GAP-16/29) |
| 常に最前面 | 可 | 可 | 可(WM 依存) | **不可** | 同上 |
| ドッキング・自動非表示(グローバル カーソル) | 可(`GetCursorPos`) | 可(`NSEvent.mouseLocation`) | 可(`XQueryPointer`) | **不可** | Wayland のみ制約。他は未実装(GAP-30/31) |
| 通知領域/メニューバー アイコン | 可 | 可(NSStatusItem) | SNI ホストがあれば可 | 同左。**GNOME は拡張なしで不可** | GNOME のみ PLATFORM_LIMITATION(GAP-76) |
| トレイの左クリック | 復元が慣習 | クリック=メニューが慣習 | SNI ホスト依存(Activate を送らない実装あり) | 同左 | 慣習差。Win は未実装(GAP-20) |
| 単一インスタンス | 名前付き Mutex | LaunchServices が `.app` 再起動を既存へ転送 | 自前(ロック/ソケット/D-Bus) | 同左 | 方式の違い。全 OS 未実装(GAP-47) |
| 全画面アプリ検出 | `SHQueryUserNotificationState` | 他アプリの全画面判定の公開 API が乏しい(**要調査**) | `_NET_WM_STATE_FULLSCREEN`(**要調査**) | 不可 | Win は未実装、mac/X11 は代替方式が必要(GAP-26) |
| 自動起動 | Run キー / StartupTask | `SMAppService`(13+、署名) | XDG autostart | 同左 | WPF も未実装、Owner 判断(GAP-50) |
| グローバル ホットキー | `RegisterHotKey` | 要調査 | `XGrabKey` | portal 依存 | 同上(GAP-51) |
| ハイコントラスト | OS テーマ+システム色 | 「コントラストを上げる」 | DE 依存 | DE 依存 | 未実装(GAP-57) |
| ポリシーによる制限 | GPO(PolicyInspector) | MDM(別論点) | なし | なし | Windows 固有(GAP-06) |
| 「既定のアプリ」画面を開く | `ms-settings:defaultapps` | システム設定の URL スキーム(**要確認**) | 標準なし | 標準なし | Win は未実装、mac/Linux は代替要(GAP-07) |
| CJK フォント | OS 同梱 | OS 同梱 | 環境依存(同梱が必要) | 同左 | Linux は配布側の課題(GAP-55) |

---

## 5. 再利用可能な資産

### 5.1 そのまま使える(既に共有されている)

| 資産 | 場所 | 状態 |
|---|---|---|
| ブラウザー検出・既定状態・変更判定・ポリシー・設定起動 | `src/BrowserFlip.Core`(`BrowserDetector`、`DefaultBrowserService`、`DefaultBrowserState`、`ChangeTracker`、`PolicyInspector`、`SettingsLauncher`) | プロトタイプが無改造で利用(Windows アダプターは薄いラッパー) |
| 文字列資源(3 言語・122 キー) | `src/BrowserFlip.App/Resources/Strings*.resx` | プロトタイプがリンク参照(`BrowserFlip.UI.csproj:23`)。翻訳の二重管理なし |
| アイコン マスター | `assets/icon/*`、`scripts/icon/IconGen` | 共有可能(mac の icns 生成済み) |

### 5.2 UI 非依存で移植しやすい WPF 側ロジック

| 資産 | 場所 | 依存 | 移植の容易さ |
|---|---|---|---|
| `AutoHideController`(自動非表示の状態機械) | `src/BrowserFlip.App/Desktop/AutoHideController.cs` | 時刻と入力を外から与える純粋クラス | 高(そのまま共有層へ) |
| `DockLayout`(スナップ・配置・向き・帯寸法の計算) | `Desktop/DockLayout.cs` | `PixelRect` 等の独自値型のみ | 高 |
| `UserSettings` の検証規則 | `Services/UserSettings.cs` | `System.Text.Json` のみ(WPF 型なし。`DockEdge`/`PixelRect` は Desktop 名前空間の独自型) | 高(OS 別パスだけ差し替え) |
| 変更追跡の待機制御(Poll/OnActivated/Handle、部分適用猶予) | `ViewModels/MainViewModel.cs:188-357` | `DispatcherTimer`、`ImageSource` を除けば純粋 | 中(タイマーと画像型を抽象化) |
| 文言ロジック(バッジ・ヒント・ツールチップ・読み上げ名) | `ViewModels/BrowserCardViewModel.cs` | `ImageSource` のみ | 高 |
| メニュー モデル(トレイ/バー共通、切替サブメニュー) | `Desktop/Abstractions.cs`(`TrayMenuItem`)、`DesktopCoordinator.BuildMenuModel` | 純粋なレコード | 高(`StatusAreaMenu` へ統合) |
| `ShellViewModel` の状態(最前面・モード・ドッキング・テーマ・バー寸法・ビュー) | `ViewModels/ShellViewModel.cs` | `System.Windows.Controls.Orientation` 1 か所のみ | 高 |
| 単一インスタンス(Windows) | `Services/SingleInstance.cs` | Win32 の名前付きオブジェクト | Windows アダプターとして流用 |
| 全画面検出・モニター・トレイの Win32 実装 | `Desktop/Win32/*` | P/Invoke | Windows アダプターとして一部流用(トレイは Avalonia 標準で足りるか要判断) |
| テストの方針と資産 | `tests/BrowserFlip.App.Tests/Desktop/*`(フェイクのモニター・カーソル・時計で `DesktopCoordinator` を動かす) | xUnit | 状態機械・配置計算のテストは移植可能 |

### 5.3 プロトタイプ側の資産(製品に持ち込む価値があるもの)

- **能力モデル**(`UI/Platform/PlatformCapabilities.cs`、各 OS の `*Capabilities`): OS/セッションで不可能な機能を無効化し理由を表示する仕組み。Wayland・GNOME の制約を正直に扱える。
- **未確定と失敗の区別**(`SwitchOutcome`、`MainViewModel.Describe`): macOS の長時間同意ダイアログに対応した精緻な状態表現。WPF の `ChangeTracker` と統合する価値がある。
- **自己診断**(`--selftest`、`Diagnostics/SelfTest.cs`、`CapabilityReport`)と設定の隔離(`--settings-path` の fail-closed)。
- macOS アプリケーション メニュー(`Menus/MacApplicationMenu.cs`、E2E 確認済み)、mac/Linux の検出・切替・アイコン アダプター。

---

## 6. 製品化計画案(R5 以降の候補)

> 以下は**候補**であり確定したロードマップではない。各段階の終わりで止められる構成にしている。

### 6.1 完全継承に必要な作業(Windows で WPF v0.3.0 と同等にする)

1. **アプリのライフサイクル**: `ShutdownMode=OnExplicitShutdown`、×で隠して常駐、トレイ左クリック復元、単一インスタンス(GAP-17/20/47/48/49)。
2. **設定の受け皿**: `UserSettings` を共有層へ移し全 16 項目+検証規則を持たせる。WPF 設定からの移行(GAP-44/45)。
3. **切替体験の同等化**: 変更追跡(Poll/復帰時再確認/部分適用/他アプリ)、重大度付きメッセージ、管理下の警告、既定のアプリを開く、アイコン index 修正(GAP-04〜11)。
4. **フローティング ツールバー**: ブラウザー ボタン列 → ホーム/ピン/オプション → 位置補正 → 向き・サイズ → ドッキング → 自動非表示 → BF-01(GAP-27〜36)。`AutoHideController`/`DockLayout` をそのまま移す。
5. **画面**: 製品ヘッダー、メニュー バー(表示確認込み)、設定画面のページ化とキャンセル、About の Win/Linux 導線、5 ビュー(GAP-13〜15、18、38〜43、65)。
6. **品質要件**: アクセシビリティ、ハイコントラスト、テーマ選択、言語別フォント、複数モニター/DPI(GAP-40、55〜61)。
7. **配布**: Windows 版 Avalonia のリリース パイプライン、第三者表示、app.manifest の明示(GAP-53、66、70)。

### 6.2 クロスプラットフォーム共通機能(共有層に置くもの)

- 共有 VM: 現行 `MainViewModel` に WPF の待機制御・文言・メッセージ モデルを統合。
- 共有状態: `ShellViewModel` 相当(最前面・モード・ドッキング・テーマ・ビュー)。
- 共有計算: `DockLayout`、`AutoHideController`、`FitInside`。
- 共有メニュー定義: トレイ・ツールバー・メニュー バーを 1 つのモデルから生成(`StatusAreaMenu` を拡張)。
- 共有設定ストア: 検証付き `UserSettings`+OS 別パス。
- 能力モデルによる機能の可否表示。

### 6.3 プラットフォーム固有機能(境界インターフェイスの裏に置くもの)

| 境界(案) | Windows | macOS | Linux |
|---|---|---|---|
| `ISingleInstance` | Mutex+Event(既存) | LaunchServices+ロック | UNIX ソケット/D-Bus |
| `ICursorService`(自動非表示) | `GetCursorPos` | `NSEvent.mouseLocation` | X11 `XQueryPointer`/Wayland 不可 |
| `IFullScreenDetector` | `SHQueryUserNotificationState`(既存) | 要調査 | X11 要調査/Wayland 不可 |
| `IDefaultAppsLauncher`(OS 設定を開く) | `ms-settings:defaultapps`(Core) | 要調査 | DE 別/無し |
| `IAutostart`(Owner 判断後) | Run/StartupTask | SMAppService | XDG autostart |
| 常駐形態 | トレイ常駐 | Dock または LSUIElement | SNI 有無で分岐 |

### 6.4 共通 UI/UX 改善(プロトタイプ由来の課題)

- 検証用表示の撤去(「Avalonia prototype」、起動回数、設定パスの常時表示、ProgID 表示)→ 詳細ページへ(GAP-72)。
- 言語選択を自称表示に(GAP-39)。
- 直書き色をテーマ リソース化(GAP-37/56)。
- エラーは色と文言で区別、技術詳細は折りたたみ(GAP-11/67)。
- 各 OS の流儀に合わせた用語(Windows「終了」/mac「終了(Quit)」は対応済み)、ショートカット(GAP-61)。

### 6.5 段階ロードマップ案(正式リリースまで)

| 段階 | 目的 | 主な内容(GAP) | 出口条件 |
|---|---|---|---|
| R5-A | Windows の土台 | WIN-D01〜03 完了、GAP-17/20/47/44/18(実機確認) | Windows 実機で常駐・単一インスタンス・メニュー表示を目視確認 |
| R5-B | 切替体験の同等化 | GAP-04〜11、21、25、40、48 | WPF と同じ操作で同じ結果・同じ文言 |
| R6-A | ツールバー同等化 | GAP-27〜36(Win/mac/X11)、59 | ドッキング・自動非表示の受入(backlog §4 の条件 3〜6 を流用) |
| R6-B | 品質要件 | GAP-55、57、60、61、14(Owner が選んだビュー) | アクセシビリティ・高コントラスト・3 言語・DPI 100〜225% の受入 |
| R7 | 配布 | GAP-66、70、71、53、45(移行) | 3 OS の署名済み(または Owner が認めた形の)配布物 |
| R8 | 並行提供 → WPF 廃止判断 | WPF との並行配布、利用者の移行 | Owner が WPF 廃止を承認 |

---

## 7. 製品レベル受入基準案

> 「END_TO_END_VERIFIED(人が実機で操作して確認)」を各 OS で満たすことを前提とする。CI や headless の結果だけで合格としない。

### 7.1 共通(3 OS)

1. ブラウザー一覧・現在の既定が OS の実際の状態と一致し、手動更新・ウィンドウ復帰時・切替後に自動で更新される。
2. 切替は各 OS の正規手段でのみ行い、BrowserFlip が関連付けを直接書き換えない(Windows: UserChoice 非書き込み、Linux: 確認ダイアログなしで `xdg-settings` を実行しない)。
3. 切替結果を「適用/部分適用/別アプリに変更/変更なし/未確定(OS の確認待ち)」で区別して表示し、未確定を失敗と表示しない。
4. 3 言語のすべての画面・メニュー・ツールチップ・エラーが、実行中の言語切替に即時追随し、英語の固定文字列が残らない。
5. ライト/ダーク/ハイコントラストで文字と状態が判読できる。状態を色だけで示さない。
6. キーボードのみで全操作でき、スクリーンリーダーが全操作要素の名前と状態の変化を読み上げる。
7. 設定は即時保存され、1 項目が壊れても他の項目は保持され、WPF v0.3.0 の設定ファイルを引き継げる(Windows)。
8. 二重起動で 2 つ目が既存インスタンスを前面に出して終了し、アイコンが 2 つにならない。
9. モニターの切断・解像度/拡大率変更・スリープ復帰の後も、すべてのウィンドウが画面内にある。
10. OS/セッションで不可能な機能は無効化され、理由が表示される(黙って失敗しない)。

### 7.2 Windows(WPF v0.3.0 からの退行なし)

- `backlog.md §4` の受入条件 1〜9 と、v0.3.0 の 5 ビュー・メニュー バー・設定ウィンドウ・通知領域クイック切替を、Owner が選んだ範囲で満たす。
- ×で終了しない/トレイ左クリックで元の画面を元の位置に戻す/Explorer 再起動後にアイコンが戻る。
- 管理者権限を要求しない。100/125/150/200% と拡大率の異なる 2 モニターで崩れない。

### 7.3 macOS

- メニューバー アイコンとアプリケーション メニューが製品名・3 言語で表示され、About・設定(⌘,)・終了(⌘Q)が動作する(R3/R4 で確認済みの水準を維持)。
- OS の同意ダイアログに応答した結果が、アプリを閉じずに数分後でも反映される。
- Owner が決めた常駐形態(Dock 有無)どおりに振る舞う。署名・公証の状態を正しく表記する。

### 7.4 Linux

- X11(KDE/GNOME)と Wayland(KDE/GNOME)の 4 通りで、能力表の判定が実際の挙動と一致する。
- GNOME(拡張なし)でトレイが無い場合の常駐形態が Owner の決定どおり。
- CJK フォントが表示できる配布物(AppImage 等)が x64/arm64 で起動する。

---

## 8. Owner 判断が必要な事項

| # | 論点 | 関連 GAP | 選択肢(例) |
|---|---|---|---|
| 1 | 第三者依存ゼロ要件の改定(Avalonia 採用) | GAP-73 | 改定して統合版へ/Windows は WPF を継続 |
| 2 | Windows で WPF を置き換えるか、並行提供の期間 | 全体 | R8 で並行 → 廃止/当面 WPF を正式版として維持 |
| 3 | 5 ビューのどれを継承するか | GAP-14/15 | 全部/クラシック+1 つ/新規の統合ビュー |
| 4 | ツールバーの位置付け(メイン画面と排他のモードか、併存する補助ウィンドウか) | GAP-28/36 | WPF のモード方式/プロトタイプの併存方式 |
| 5 | 設定ファイルの場所(Local か Roaming か)と WPF 設定の移行 | GAP-45 | `%LOCALAPPDATA%`(WPF 互換)/`%APPDATA%` |
| 6 | macOS の常駐形態 | GAP-77 | 通常アプリ+Dock/メニューバー専用(LSUIElement) |
| 7 | トレイが無い Linux(GNOME)での常駐形態 | GAP-76 | 閉じたら終了/最小化で残す/拡張の案内のみ |
| 8 | Wayland で XWayland を使って機能を得るか | GAP-75 | ネイティブ Wayland で機能制限/XWayland 強制(実行時検証が前提) |
| 9 | 新機能の要否: 自動起動・ホットキー・通知・更新確認・ログ・透明度・プロトコル登録 | GAP-24/37/50/51/52/68/69 | 個別に可否 |
| 10 | 署名・公証(Apple Developer Program、Windows コード署名) | GAP-71 | 費用・体制の判断 |
| 11 | 検証用表示の扱い | GAP-72 | 撤去/詳細ページへ移動 |
| 12 | 起動引数名(`--settings` と `--settings-path`) | GAP-46 | 両対応/一本化 |

---

## 9. 検証できなかった事項

1. **Windows/Linux のメニュー バーが実際に表示されるか(GAP-18)。** コードは `NativeMenu.SetMenu(this, …)` で **Application** に取り付けており(`App.axaml.cs:218`)、`MainWindow.axaml` に `NativeMenuBar` は無い。同ファイル `:81-82` のコメントも「Windows/Linux では Application 取り付けのメニューは誰も読まない」としている。一方 `docs/windows-handover.md:93,174` と `prototypes/avalonia/README.md:205` は「Windows ではウィンドウ メニュー(ファイル/表示/設定)から到達できる」と記載している。**コードとドキュメントが食い違っており、実機確認が必要。** 表示されていない場合、Windows/Linux の設定導線はトレイと画面のボタンの 2 経路になる。 **→ Windows は 2026-12-01 に実測で決着:表示されない(UI Automation・`GetMenu` とも 0)。Linux は未実測のまま。**
2. **メイン ウィンドウを閉じた後の挙動(GAP-17)。** `ShutdownMode` 未設定(Avalonia 既定 `OnLastWindowClose`)で、ツールバーが一度でも生成されていれば非表示でもプロセスが残る可能性がある。その状態でトレイ「BrowserFlip」から閉じた `MainWindow` に `Show()` すると例外になる可能性がある(Avalonia は閉じたウィンドウの再表示を許さない)。**実行して確認していない。**
3. **Avalonia の `TrayIcon` が Windows で Explorer 再起動(TaskbarCreated)・DPI 変更・Win+B のキーボード操作に対応するか(GAP-20/23)。** 本リポジトリ外(Avalonia 本体)の挙動のため未確認。
4. **Windows でのタイトルバーのダーク化(GAP-58)、マニフェスト相当の設定(asInvoker、PerMonitorV2、longPath)(GAP-53)。** SDK 既定・Avalonia 本体に依存。
5. **XWayland 上での最前面・位置指定**(GAP-75)。コード自身が「上流ソースから読んだもので実行時未検証」と明記(`LinuxCapabilities.cs:148-155`)。
6. **macOS での「既定のブラウザー」設定画面への URL スキーム、他アプリの全画面判定方式、グローバル ホットキー方式**(GAP-07/26/51)。公開 API の調査が必要。
7. **WIN-D01/D02/D03**(GAP-62〜64)。別途修正中のため調査していない。
8. **Avalonia のアクセシビリティ対応度(UIA / NSAccessibility / AT-SPI)**(GAP-60)。本リポジトリで名前を付けていないことは確認したが、付けた場合に 3 OS で読み上げられるかは未確認。
9. **配布スクリプト(`macos/bundle.sh`、`linux/make-appimage.sh`)が第三者表示を同梱するか**(GAP-66)。中身を精読していない。
10. **DesktopCoordinator の細部**: 1,786 行のうち配置・DPI 跨ぎ(`:739-1043`)は構造と要約コメントを中心に読み、全分岐は追っていない。行として挙げた機能(ドッキング・自動非表示・表示変更対応)の存在は確認済み。
11. 本調査はアプリを**起動していない**。プロトタイプの Windows 実機挙動は `r3-r4-outcome.md §7-1` のとおり `DEFERRED`(CI でのみ実行)。
