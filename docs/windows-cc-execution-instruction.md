# Windows CC 実行指示書(BrowserFlip R3/R4 — Windows 実機受入と最終統合)

本書は **Windows 側の Claude Code(CC)が新規セッションからそのまま実行する完全な指示書**である。Owner は本書の全文を Windows 側 CC に貼り付けるだけでよい。ファイルの手動コピーは前提としない。必要なものはすべて GitHub から取得する。

背景の確定記録は [r3-r4-outcome.md](r3-r4-outcome.md)、Windows 側の検証項目の正は [windows-handover.md](windows-handover.md) である。本書は**実行順序と判断基準**を定める。検証項目の内容は windows-handover.md §3 を参照し、本書では重複して定義しない。

---

## 0. 作業方針

- 可能な作業は**まとめて自律的に実行する**。軽微な判断(作業ディレクトリ名、コミットの分け方、ログの置き場所など)について Owner に逐次確認しない。
- ただし **Owner の関与が不可欠な事項**(§5 の目視・操作、既定ブラウザーの実変更、`sxrsing` による正式 Review 承認、`FINAL_INTEGRATION` の判定)は省略しない。これらは **§5.3 の一覧にまとめて一度に提示する**。
- **未検証の項目を PASS として報告しない。** CI の合格を物理実機受入として報告しない。CI を実行していないものを PASS として報告しない。

## 1. プロジェクトの目的と現在地

BrowserFlip は既定ブラウザーを切り替えるデスクトップ ユーティリティである。出荷中の製品は Windows 版 WPF アプリ(v0.3.0)。R2〜R4 では、Avalonia による **Windows / macOS / Linux 統合プロトタイプ**(`prototypes/avalonia/`)を開発した。プロトタイプは `BrowserFlip.slnx` にもリリースにも含まれない。

| 項目 | 状態 |
| --- | --- |
| `MAC_OWNER_ACCEPTANCE` | **PASS**(HEAD `e2b729a`) |
| `MAC_DEVELOPMENT` | **COMPLETED** |
| `WINDOWS_PHYSICAL_ACCEPTANCE` | **DEFERRED** ← **本書の主対象** |
| `FINAL_INTEGRATION` | **PENDING_WINDOWS_ACCEPTANCE_AND_REVIEW** ← **本書の主対象** |
| `RELEASE` | **NOT_AUTHORIZED**(本書の範囲外。公開しない) |

## 2. 基準情報

| 項目 | 値 |
| --- | --- |
| GitHub リポジトリ | `https://github.com/tlzs-oss/browserflip` |
| Windows ローカル パス(主リポジトリ) | `C:\workspace\00_projects\browserflip` |
| 補助 worktree の置き場 | `C:\workspace\10_worktrees\browserflip\` |
| PR #10(R2) | `feat/unified-cross-platform-r2` → base `main`。head `083c01f` |
| PR #13(R3/R4) | `feat/unified-cross-platform-r3r4` → base `feat/unified-cross-platform-r2`(スタック PR) |
| macOS 受入済みコード SHA | `e2b729a` |
| 引継ぎ文書の SHA | `3ec4500`(windows-handover.md / r3-r4-outcome.md) |
| PR #13 の最新 head | 本書を追加した文書コミット(`[skip ci]` 付き。この head には CI 結果が無く、PR は `BLOCKED` 表示になる。最後に CI が合格した head は `3ec4500`)。**値は必ず `gh pr view 13` で実測する** |
| `main` の HEAD(引継ぎ時点) | `f9166eb` |
| 必須 Review | 承認 1 件。承認者 **`sxrsing`**。`dismiss_stale_reviews: true`(push で承認は失効する) |
| 必須チェック(main のブランチ保護) | `Build, test & checks` / `Analyze (csharp)` / `Dependency review` / `TruffleHog OSS` / `macOS Core build & test`。`strict: true`(base の最新を含む必要あり)。会話の解決が必須 |
| マージ後のブランチ自動削除 | 有効(`delete_branch_on_merge: true`) |

> 上記は引継ぎ時点の値である。**開始時に必ず実測し、差異があれば最初の報告で明記する。**

### 引継ぎ文書(GitHub 上の所在)

| 文書 | URL |
| --- | --- |
| windows-handover.md | `https://github.com/tlzs-oss/browserflip/blob/feat/unified-cross-platform-r3r4/docs/windows-handover.md` |
| r3-r4-outcome.md | `https://github.com/tlzs-oss/browserflip/blob/feat/unified-cross-platform-r3r4/docs/r3-r4-outcome.md` |
| windows-cc-execution-instruction.md(本書) | `https://github.com/tlzs-oss/browserflip/blob/feat/unified-cross-platform-r3r4/docs/windows-cc-execution-instruction.md` |

## 3. 状態確認と既存作業の保全(読み取り専用から始める)

```powershell
cd C:\workspace\00_projects\browserflip
git remote -v                       # origin = https://github.com/tlzs-oss/browserflip.git であること
gh auth status                      # 有効アカウントを確認(下記注意)
git status -sb
git stash list
git worktree list
git branch -vv
git fetch origin --prune
git log --oneline -1 origin/main
gh pr view 10 --json headRefOid,baseRefName,reviewDecision,mergeable,mergeStateStatus,statusCheckRollup
gh pr view 13 --json headRefOid,baseRefName,reviewDecision,mergeable,mergeStateStatus,statusCheckRollup
gh api repos/tlzs-oss/browserflip/branches/main/protection
```

- **未コミット変更・stash・既存 worktree があれば変更しない。** 削除、reset、checkout による上書きを行わない。内容を一覧化して報告に含め、作業は別の worktree で行う。
- 主リポジトリ(`main` をチェックアウト)が clean で origin と一致している場合だけ `git pull --ff-only` してよい。
- **GitHub アカウントについて:** この機には `tlzskk` と `sxrsing` の両アカウントがログイン済みの場合がある。作業は **`tlzskk`** で行う。**CC が `gh auth switch` 等で `sxrsing` に切り替えて Review を承認してはならない。** それは承認ルールの回避(実質的な自己承認)にあたる。承認は `sxrsing` 本人(Owner)が行う。

## 4. 対象ブランチの取得と worktree

```powershell
$wt = 'C:\workspace\10_worktrees\browserflip\r3r4-handover'
git worktree list    # 既に $wt があれば再利用する(clean かつ origin と一致を確認)
# 無い場合のみ:
git worktree add $wt -b feat/unified-cross-platform-r3r4 origin/feat/unified-cross-platform-r3r4
cd $wt
git pull --ff-only
```

ローカル ブランチ `feat/unified-cross-platform-r3r4` が既にあり origin と食い違う場合は、上書きせず `git log --oneline origin/feat/unified-cross-platform-r3r4...feat/unified-cross-platform-r3r4` で差分を確認して報告する。

続けて、**取得した worktree 内の**以下を全文読む(本書はこれらの代わりにならない)。

1. `docs/windows-handover.md`(検証項目、統合順序、禁止事項)
2. `docs/r3-r4-outcome.md`(確定記録、残存事項 §7)
3. `prototypes/avalonia/README.md`(ビルド・実行・自己診断の手順)
4. `docs/cross-platform-dev.md`(`scripts/dev.ps1`。PowerShell 7 が必要)

## 5. Windows 物理実機受入

### 5.1 ビルド、テスト、自己診断(CC が自律実行)

一時出力は `C:\workspace\80_tmp\browserflip\<run-id>\`、保存すべき証跡は `C:\workspace\30_test\browserflip-windows-r3r4\` に置く。**`C:\temp` や `C:\tmp` は使わない**(windows-handover.md §4 の例示パスはこの規範で読み替える)。

```powershell
cd C:\workspace\10_worktrees\browserflip\r3r4-handover
dotnet --list-sdks                  # global.json: 10.0.100 / latestFeature

# 1) 出荷中 WPF 製品とクロスプラットフォーム Core(退行がないこと)
pwsh ./scripts/dev.ps1 check

# 2) プロトタイプ(Windows では net10.0 と net10.0-windows の両方)
cd prototypes\avalonia
dotnet build BrowserFlip.Prototype.slnx -c Release
dotnet test tests\BrowserFlip.Prototype.Tests\BrowserFlip.Prototype.Tests.csproj -c Release

# 3) publish
$ev = 'C:\workspace\30_test\browserflip-windows-r3r4'
dotnet publish src\BrowserFlip.Prototype.Desktop\BrowserFlip.Prototype.Desktop.csproj `
  -c Release -f net10.0-windows -o "$ev\publish-win" --nologo

# 4) 自己診断(設定ファイルは必ず隔離する)
$run = "C:\workspace\80_tmp\browserflip\selftest-$(Get-Date -Format yyyyMMdd-HHmmss)"
New-Item -ItemType Directory -Force $run | Out-Null
$p = Start-Process "$ev\publish-win\BrowserFlipPrototype.exe" `
  -ArgumentList '--selftest', "$ev\selftest-out", '--settings-path', "$run\settings.json" `
  -Wait -PassThru
$p.ExitCode                          # 0 = 全件合格 / 2 = FAIL / 3 = PENDING
Get-Content "$ev\selftest-out\capability-report.txt"
```

期待値(CI と同じ):`RESULT: PASS pass=11 pending=0 skipped=1 unsupported=1`、テスト件数は r3-r4-outcome.md §4 の値。差があれば欠陥候補として §6 で扱う。

- **`--switch-default` は渡さない。** 既定ブラウザーの実変更は Owner 操作でのみ行う(§5.2)。
- **ユーザー自身の設定ファイルを書き換えない。** 設定画面下部に表示される設定パスが隔離ファイルを指すことを確認する。
- 結果は分類([r3-r4-outcome.md §6](r3-r4-outcome.md))で記録する。ここまでで到達するのは `NATIVE_RUNTIME_VERIFIED` / `DESKTOP_SESSION_VERIFIED` までであり、**`END_TO_END_VERIFIED` ではない。**

### 5.2 Owner による目視・操作(省略不可)

windows-handover.md **§3.1〜§3.7 の全項目**を Owner に実施してもらう。CC は事前に、アプリの起動(`--settings-path` で隔離した設定を使う起動コマンド)と、項目ごとに「何を見て何を答えればよいか」を一枚のチェックリストにまとめて提示する。特に次は独立した項目として確認する。

- 通知領域アイコンの**表示**と**クリックでメニューが開くこと**(別項目。macOS の MAC-D6 の経緯)
- 設定画面の 3 経路と、「常に手前に表示」**ON / OFF の両方**で設定ウィンドウが前面に出ること
- en / ja / zh-CN の**実行中切替**で全 UI が即座に追随すること
- フッターの `設定…` ラベルが切れていないこと(r3-r4-outcome.md §7-8)
- 出荷中 WPF 製品 v0.3.0 が従来どおり動くこと
- **既定ブラウザーの変更と復元(§3.6)は Owner の明確な承認を得てから、Owner の操作で行う。** 元の既定ブラウザーを事前に記録する。API 呼び出しの成功を実切替成功と報告しない。

### 5.3 Owner への一括依頼

Owner の対応が必要な事項は、**次の 1 通にまとめて**提示する(準備が整った時点で 1 回。修正後の再確認が必要になった場合のみ追加で 1 回)。

1. §5.2 のチェックリスト(結果記入欄付き)
2. 既定ブラウザー変更・復元の実施可否
3. PR #10 / #13 の Review 依頼(§8 の準備が整っていれば同時に)

Owner の回答は項目ごとに `END_TO_END_VERIFIED` / 不合格 / 未確認 に分類して記録する。**回答の無い項目は未確認のまま扱う。**

## 6. 欠陥の修正方針

- 修正は **R3/R4 の受入に必要な最小限**に限る。新機能、R5 候補([r5-candidates.md](r5-candidates.md))、リファクタリングは行わない。
- **出荷中 WPF 製品(`src/`)を変更しない。** プロトタイプ側の欠陥はプロトタイプ側で直す。`src/` に及ぶ必要がある場合は修正せず残存事項として記録し、Owner に提示する。
- 修正は `feat/unified-cross-platform-r3r4`(PR #13)へ積む。R2 由来の欠陥でも PR #10 のブランチには積まない(#10 の Review 範囲を変えないため)。理由を PR #13 に記載する。
- 欠陥ごとに:再現手順 → 原因(上流の制限と結論づける場合は**固定バージョンの上流ソースを読んでから**)→ 修正 → 回帰テストの追加 → 実機での再確認。
- 直せないもの、直す判断をしないものは `docs/r3-r4-outcome.md` §7 に残存事項として追記する。
- 修正は**複数件をまとめてローカルで統合**し、§7 のローカル回帰を通してから 1 回で push する。

## 7. ローカル回帰、独立レビュー、CI(Local-First CI / Deferred Cloud CI)

1. **ローカル回帰**(修正があった場合は必須):§5.1 の 1)〜4) を再実行し、件数・`RESULT:` 行を記録する。
2. **独立レビュー**(修正があった場合は必須):修正差分を、作成者の結論を渡さずにレビュー用エージェント(`/code-review` 等)へかける。指摘への対応を記録する。修正が文書のみの場合は省略してよい。
3. **push は最終候補で 1 回**にまとめる。途中経過を逐次 push して GitHub Actions を反復起動しない。
4. **Cloud CI は最終候補に対して実行する。** 必須チェックを省略しない。ワークフロー、ブランチ保護、必須チェックの設定を変更しない。
5. **CI が走っていない、または完了していない状態を PASS と報告しない。** 文書のみのコミットに `[skip ci]` を付けた場合、その head には必須チェックが無く、マージは保護ルールにより阻止される。そのままマージ可能と報告しない。

## 8. PR #10 / #13 の統合

### 8.1 依存関係と順序

```
main
 └─ PR #10  feat/unified-cross-platform-r2      base = main
      └─ PR #13  feat/unified-cross-platform-r3r4   base = feat/unified-cross-platform-r2
```

推奨順序(windows-handover.md §2 と同じ):

1. **PR #10 を最新の `main` に追随させる。** 引継ぎ時点で #10 は `BEHIND`(`strict: true` のため、このままではマージできない)。`gh pr update-branch 10`(マージ コミット方式。強制 push は使わない)。これにより #10 の CI が再実行される。
2. #10 の必須チェック合格を確認し、**`sxrsing` の承認**を得る(push 後に承認された状態であること。`dismiss_stale_reviews: true`)。
3. **PR #10 をマージする**(通常のマージ。管理者バイパス不可)。`delete_branch_on_merge: true` のため `feat/unified-cross-platform-r2` は自動削除され、GitHub が **#13 の base を `main` へ自動で付け替える**。付け替わらなかった場合は `gh pr edit 13 --base main`。
4. **#13 を最新の `main` に追随させる**(`gh pr update-branch 13`)。base の付け替えだけでは CI は再実行されないため、この更新で #10 を含む状態での**全チェックを走らせる**。
5. #13 の全チェック(必須 5 件 + Windows / macOS / Linux プロトタイプ + CodeQL)合格と **`sxrsing` の承認**(最終 head に対して)を確認する。未解決の会話を残さない。
6. **PR #13 をマージする。**

`update-branch` で衝突が出た場合は、作業 worktree で `main` をマージして解決し、§7 のローカル回帰を通してから push する。rebase と強制 push は使わない。

### 8.2 正式な Review の取得

- Review 依頼は `gh pr edit <n> --add-reviewer sxrsing`(指名済みなら不要)と、§5.3 の一括依頼で行う。Owner には、各 PR の head SHA、CI 結果、実機受入の結果、残存事項を提示する。
- **承認されるまでマージしない。** 待機中に CC が承認を代行する、アカウントを切り替える、保護ルールを一時的に緩める、`--admin` でマージする、のいずれも行わない。
- 承認待ちで作業が止まる場合は、その時点の状態を報告して停止してよい(§12 の中間ステータス)。

## 9. 統合後の検証

```powershell
cd C:\workspace\00_projects\browserflip
git switch main          # 主リポジトリが main でない場合は状態を確認してから
git pull --ff-only
pwsh ./scripts/dev.ps1 check
cd prototypes\avalonia
dotnet test tests\BrowserFlip.Prototype.Tests\BrowserFlip.Prototype.Tests.csproj -c Release
```

- `main` への push で走る CI(ci / codeql / secret-scan)の結果を確認する。
- `git diff --name-only <R2 の base>..main -- src/` が R2〜R4 由来の変更を含まないこと(出荷中製品に影響が無いこと)を確認する。
- `CHANGELOG.md` にリリース エントリーを追加しない。タグを作らない。

## 10. Git 資産の安全なクリーンアップ

マージ完了を `gh pr view` で確認した**後でのみ**行う。

- リモート:`feat/unified-cross-platform-r2` / `-r3r4` は自動削除される。自動削除されていない場合、**マージ済みを確認してから**削除する。未マージのブランチは削除しない。
- ローカル:`git worktree list` で本作業の worktree(`C:\workspace\10_worktrees\browserflip\r3r4-handover`)が clean であることを確認してから `git worktree remove` する。続けて `git branch -d feat/unified-cross-platform-r3r4`(`-D` は使わない。拒否された場合は未統合として残し報告する)。
- 他セッションが作成した worktree、ブランチ、stash には触れない。
- `C:\workspace\80_tmp\browserflip\<run-id>\` の本作業分は削除してよい。`C:\workspace\30_test\browserflip-windows-r3r4\` の証跡は**削除しない**。
- macOS 側の証跡(`~/workspace/30_test/browserflip-macos-d7/`、`-d9/`)は Windows 側には存在しない。存在しないことを欠落として扱わない。

## 11. 残存事項の管理

- r3-r4-outcome.md §7 の 8 項目のうち、Windows で解消できるのは **#1(Windows 物理実機検証)と #8(フッター行の余白)**。他は Windows 側では解消しない。状態を変えずに引き継ぐ。
- 新たな残存事項は `docs/r3-r4-outcome.md` §7 に追記する(PR #13 のマージ前なら同 PR に含める。マージ後に発生したものは最終報告に記載し、文書への反映は Owner の指示を待つ)。
- 状態語は `PASS` / `FAIL` / `未確認` / `DEFERRED` / `UNSUPPORTED` を使い分け、推測で `PASS` にしない。

## 12. 完了条件と最終報告

### 完了条件

1. §5.1 の自動検証と §5.2 の Owner 実機確認が実施され、**確認できた項目と確認できなかった項目が分けて記録されている**
2. 発見された欠陥が修正済み、または残存事項として記録済み
3. PR #10 / #13 が `sxrsing` の承認と全必須チェック合格のもとで、§8 の順序で `main` にマージ済み
4. 統合後の検証(§9)とクリーンアップ(§10)が完了
5. `RELEASE` は `NOT_AUTHORIZED` のまま

### 最終報告(簡潔に)

1. 開始時の実測状態と、本書の基準値との差異
2. Windows 実機受入の結果(項目ごとの分類)と自己診断の `RESULT:` 行・テスト件数
3. 発見した欠陥と対応(修正コミット SHA / 残存事項)
4. 独立レビューの結果
5. PR #10 / #13 の最終状態(マージ SHA、CI、Review)
6. 統合後の検証結果
7. クリーンアップの内容(削除したもの、残したもの)
8. R2 / R3 / R4 の最終結果と残存事項
9. Owner の判断が必要な事項(`FINAL_INTEGRATION` の判定、`RELEASE` の扱い)

最終ステータス(該当するものを 1 つ):

| ステータス | 条件 |
| --- | --- |
| `BROWSERFLIP_R2_R3_R4_INTEGRATED_PENDING_OWNER_FINAL_JUDGEMENT` | 完了条件 1〜5 をすべて満たした |
| `BROWSERFLIP_WINDOWS_ACCEPTANCE_DONE_AWAITING_REVIEW` | 実機受入は完了、`sxrsing` の承認待ち |
| `BROWSERFLIP_WINDOWS_ACCEPTANCE_AWAITING_OWNER` | Owner の目視・操作確認待ち |
| `BROWSERFLIP_WINDOWS_ACCEPTANCE_BLOCKED` | 修正できない欠陥、または判断を要する事項で停止(理由を明記) |

`FINAL_INTEGRATION` の最終判定は Owner が行う。CC は自ら `FINAL_INTEGRATION = PASS` と宣言しない。

## 13. 禁止事項

- 製品コード(`src/`)の変更、出荷中 WPF 製品 v0.3.0 の破壊
- R5 開発の開始、受入に不要な追加開発
- 新バージョンの公開、タグ作成、リリース ワークフローの手動起動
- 管理者バイパス(`--admin` マージ、保護ルールの一時解除)
- 自己承認、`sxrsing` アカウントへの切替による承認、その他承認ルールの回避
- 未承認 PR のマージ、必須チェック未合格でのマージ
- 強制 push、公開ブランチの rebase
- 未統合ブランチの削除、他セッションの worktree・ブランチ・stash の操作
- ワークフロー、ブランチ保護、必須チェック設定の変更
- 必要な成果物・検証証跡の削除
- 未検証事項を PASS として報告すること、CI 合格を物理実機受入として報告すること
- Owner の明確な承認なしに実機の既定ブラウザーを変更すること
- ユーザー自身の設定ファイルを検証で上書きすること(必ず `--settings-path` で隔離)
- `C:\temp` / `C:\tmp` やワークスペース ルート直下への一時ファイル作成
- 受入と統合に不要な追加調査、文書作成、ガバナンスの拡大
