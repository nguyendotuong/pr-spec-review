# Dùng pr-spec-review với các agent khác

[English](other-agents.md)

`pr-spec-review` theo định dạng mở [Agent Skills](https://agentskills.io/specification): một thư mục có `SKILL.md`, `references/` và `scripts/`. Agent nào hỗ trợ Agent Skills và chạy được lệnh shell trên máy bạn thì dùng được skill. Tài liệu này hướng dẫn cài và gọi skill ngoài Claude Code, và chỉ ra những gì khác đi.

Đường dẫn và lệnh dưới đây đã đối chiếu với tài liệu của từng hãng ngày 2026-12-19 (mục 8). Chúng thay đổi giữa các phiên bản; nếu skill không hiện, xem trang của hãng.

## 1. Agent nào dùng được

Skill chạy `git`, `gh` hoặc `az`, và `dotnet` trên máy bạn, khi benchmark thì thêm database local, k6 hoặc công cụ trình duyệt. Agent không chạy được lệnh trên máy thì không dùng được.

| Agent | Dùng được? | Ghi chú |
|---|---|---|
| Claude Code | Có | Chỉ chạy khi được gọi tên (`disable-model-invocation`) |
| GitHub Copilot: CLI, agent mode trong VS Code | Có | VS Code cũng tôn trọng `disable-model-invocation` |
| OpenAI Codex: CLI, IDE extension | Có | Sandbox: xem mục 6 |
| Antigravity CLI và app | Có | Gemini CLI đã được thay bằng Antigravity CLI từ 2026-06-18 với người dùng gói miễn phí và Google One; Gemini CLI đọc cùng `~/.agents/skills` |
| Copilot cloud agent và code review trên GitHub.com | Một phần, chưa thử | Chạy trên máy của GitHub: không benchmark được với database local của bạn, và báo cáo không được ghi trên máy bạn |
| Cursor | Chưa kiểm chứng | Trang skills của Cursor chuyển hướng sang một site khác lúc viết tài liệu này |
| Trợ lý chỉ có chat (chat trên web hoặc điện thoại) | Không | Không chạy được lệnh trên máy bạn và không đọc được repository của bạn |

## 2. Cần cài sẵn

Giống như với Claude Code, dù PR thuộc stack nào:

- .NET SDK 10 trở lên (`dotnet --version`) cho tool tạo báo cáo.
- `git`, và để đọc PR: MCP server cho GitHub hoặc Azure DevOps, hoặc `gh` (`gh auth login`), hoặc `az` có extension `azure-devops` (`az login`). Không có cái nào thì agent nhờ bạn dán nội dung PR.
- Tuỳ chọn: MCP server cho Jira hoặc Azure DevOps để lấy ticket; k6, dotnet-counters, JMH hoặc Lighthouse cho benchmark (`references/stacks/<stack>.md`).

## 3. Cài đặt

Tên thư mục phải là `pr-spec-review`, trùng với `name` trong `SKILL.md`.

### Một bản cho mọi agent

GitHub Copilot, OpenAI Codex và Antigravity đều đọc `~/.agents/skills`. Clone vào đó một lần:

```bash
git clone https://github.com/nguyendotuong/pr-spec-review.git ~/.agents/skills/pr-spec-review
```

Claude Code đọc `~/.claude/skills`, nên tạo liên kết tới cùng thư mục đó.

macOS hoặc Linux:

```bash
mkdir -p ~/.claude/skills
ln -s ~/.agents/skills/pr-spec-review ~/.claude/skills/pr-spec-review
```

Windows (PowerShell; junction không cần quyền administrator):

```powershell
New-Item -ItemType Directory -Force "$env:USERPROFILE\.claude\skills" | Out-Null
New-Item -ItemType Junction -Path "$env:USERPROFILE\.claude\skills\pr-spec-review" -Target "$env:USERPROFILE\.agents\skills\pr-spec-review"
```

Cập nhật: `git -C ~/.agents/skills/pr-spec-review pull`.

### Đường dẫn của từng agent

| Agent | Cá nhân (mọi repository) | Theo repository (commit cùng code) |
|---|---|---|
| Claude Code | `~/.claude/skills/` | `.claude/skills/` |
| GitHub Copilot | `~/.copilot/skills/`, `~/.agents/skills/` | `.github/skills/`, `.claude/skills/`, `.agents/skills/` |
| OpenAI Codex | `~/.agents/skills/` | `.agents/skills/` ở thư mục đang làm việc hoặc bất kỳ thư mục cha nào tới gốc repository |
| Antigravity | `~/.agents/skills/`, `~/.gemini/config/skills/` (được ưu tiên) | `.agents/skills/` |
| Gemini CLI | `~/.gemini/skills/` hoặc `~/.agents/skills/` | `.gemini/skills/` hoặc `.agents/skills/` |

**Cho cả team:** đặt skill trong `.agents/skills/pr-spec-review/` của repository; Copilot, Codex, Antigravity và Gemini CLI đều đọc ở đó. Với người dùng Claude Code, thêm `.claude/skills/pr-spec-review` là liên kết tới thư mục đó (Copilot cũng đọc `.claude/skills/`). Thay đổi trong `.agents/` và `.claude/` nên đi qua pull request có người review như mọi cấu hình agent khác.

## 4. Gọi skill

| Agent | Cách gọi |
|---|---|
| Claude Code | `/pr-spec-review <PR URL> --lang both` |
| GitHub Copilot | `/pr-spec-review <PR URL> --lang both` |
| OpenAI Codex (CLI, IDE) | `$pr-spec-review <PR URL> --lang both`, hoặc chọn trong `/skills` |
| Codex trong ChatGPT app | gõ `@` rồi chọn `pr-spec-review` |
| Antigravity | `/pr-spec-review <PR URL> --lang both` |
| Gemini CLI | nêu tên skill trong yêu cầu và đồng ý khi được hỏi bật skill |

Câu yêu cầu dùng được ở mọi agent:

```text
Dùng skill pr-spec-review để review https://github.com/<org>/<repo>/pull/123 --lang both.
Không chạy benchmark API.
```

Các tuỳ chọn (`--lang`, `--bench`, `--bench api`, `--bench web`, `--analogy on|off`, `--code-review`) là chữ trong yêu cầu; agent nào cũng hiểu như nhau.

## 5. Những gì khác đi

| Nội dung | Claude Code | Agent khác |
|---|---|---|
| Chỉ chạy khi được gọi tên | Có (`disable-model-invocation: true`); Copilot trong VS Code cũng tôn trọng trường này | Copilot CLI, Codex, Antigravity và Gemini CLI có thể tự chọn skill khi yêu cầu khớp. Mô tả của skill dặn agent chỉ chạy khi được gọi tên, nhưng muốn chắc thì hãy gọi tên. Gemini CLI hỏi trước khi bật skill. Codex cho tắt việc tự dùng skill trong cấu hình riêng của nó (xem trang skills của Codex) |
| `--code-review` | Chạy skill `code-review` của Claude Code | Chạy skill hoặc lệnh code-review của chính agent nếu có; không có thì agent nói rõ, và checklist bug ẩn (`references/checklists.md`) vẫn chạy |
| Ticket | MCP server Jira hoặc Azure DevOps, `az boards`, file local, hoặc dán | Giống vậy, qua MCP server của chính agent |
| Báo cáo | `dotnet run --project scripts/PrReport ...` | Cùng lệnh đó |

## 6. Lưu ý theo từng agent

- **Agent chạy trong sandbox (ví dụ Codex):** báo cáo được ghi vào `~/pr-reviews/`, nằm ngoài repository đang review, và `gh`, `az`, CDN của Mermaid cần mạng. Nếu sandbox chặn một trong hai, hãy cho phép khi được hỏi; skill không bao giờ ghi báo cáo vào trong repository đang review để lách.
- **Agent hỏi trước mỗi lệnh shell:** cho phép sẵn các lệnh chỉ đọc (`gh pr view`, `gh pr diff`, `git show`, `git diff`, `dotnet run --project <skill>/scripts/PrReport`) để review nhanh hơn.
- **Mọi agent:** mutation check và benchmark build và chạy code của PR; đọc connection string, cài công cụ hay khởi động app đều cần bạn đồng ý (`SKILL.md` Step 3, `references/benchmarking.md`). Đừng bật chế độ tự duyệt mọi lệnh khi review PR của người khác.

## 7. Kiểm tra cài đặt

1. Agent liệt kê được skill:
   - Copilot CLI: `/skills list`, hoặc `copilot skill list` trong terminal.
   - Codex: `/skills`.
   - Antigravity: `/skills reload` in ra các skill đã nạp; trong IDE là menu **Customizations**.
   - Gemini CLI: `/skills list`, hoặc `gemini skills list --all`.
   - Claude Code: gõ `/pr-spec-review`.
2. Chạy thử trên một PR đã merge với `--lang vi`, không benchmark.
3. Mở file HTML trong `~/pr-reviews/<repo>/PR-<n>/`. Nếu sơ đồ trống trên máy không có mạng, render lại với `--mermaid shared:<đường dẫn mermaid.min.js>`.

Lỗi thường gặp:

| Hiện tượng | Cách xử lý |
|---|---|
| Agent không thấy skill | Sai thư mục, hoặc tên thư mục khác `pr-spec-review`; khởi động lại agent |
| `gh: authentication required` | `gh auth login`; trong sandbox, kiểm tra đã cho phép mạng chưa |
| `dotnet: command not found` hoặc SDK quá cũ | Cài .NET SDK 10 trở lên |
| Verdict "Blocked" dù PR có ticket | Agent không đọc được ticket: kết nối MCP server Jira hoặc Azure DevOps, đặt ticket ở `.claude/tickets/<KEY>.md` (hoặc `ticket.file` trong profile), hoặc dán ticket |
| Skill tự chạy khi bạn chỉ nhờ review bình thường | Agent đã tự chọn skill; hãy gọi đúng tên skill bạn muốn, hoặc tắt việc tự dùng skill trong cài đặt của agent đó |

## 8. Nguồn (kiểm tra ngày 2026-12-19)

- Chuẩn Agent Skills: https://agentskills.io/specification
- GitHub Copilot: https://docs.github.com/en/copilot/concepts/agents/about-agent-skills và https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills
- VS Code: https://code.visualstudio.com/docs/agents/reference/agent-skills-reference
- OpenAI Codex: https://learn.chatgpt.com/docs/build-skills
- Gemini CLI: https://geminicli.com/docs/cli/skills/
- Antigravity: https://antigravity.google/docs/skills
