using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Treadix.AI.Contracts;
using Treadix.AI.Models;
using Treadix.AI.Services;
using Treadix.Desktop.DevExpress.Services;

namespace Treadix.Desktop.DevExpress.Views.Ai;

/// <summary>
/// Modern, kart tabanlı, Markdown biçimlendirmeli, streaming ve tema uyumlu Treadix AI Asistan arayüzü.
/// </summary>
public sealed partial class AiAssistantView : BaseModuleControl
{
    private readonly UserPreferencesStore _preferences;
    private readonly ChatHistoryRepository _historyRepo;

    private readonly ListBoxControl _lstHistory = new();
    private readonly ComboBoxEdit _cmbModels = new();
    private readonly LabelControl _lblHealth = new();
    private readonly LabelControl _lblTyping = new();
    private readonly Panel _messagesScrollHost = new();
    private readonly FlowLayoutPanel _messagesFlow = new();
    private readonly MemoEdit _txtInput = new();
    private readonly SimpleButton _btnSend;
    private readonly SimpleButton _btnStop;

    private List<ChatConversation> _conversations = [];
    private ChatConversation _activeConversation = new();
    private CancellationTokenSource? _streamCts;
    private RichTextBox? _activeStreamBox;
    private PanelControl? _activeStreamCard;

    [GeneratedRegex(@"\*\*(.+?)\*\*", RegexOptions.Compiled)]
    private static partial Regex BoldRegex();

    public override string ModuleTitle => "Treadix AI Asistan";
    public override string ModuleSubtitle => "Yerel Ollama ile salt okunur stok, satış ve finans asistanı";

    public AiAssistantView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager,
        UserPreferencesStore preferences,
        ChatHistoryRepository historyRepo)
        : base(scopeFactory, session, notifications, themeManager)
    {
        _preferences = preferences;
        _historyRepo = historyRepo;

        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            SplitterPosition = 290,
            FixedPanel = SplitFixedPanel.Panel1
        };

        // ── Left Sidebar: New Chat + History + Clean Wrapping Quick Questions ──
        var leftPanel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12) };
        var btnNew = TreadixButtonStyles.CreateButton("Yeni Sohbet Başlat", ButtonVariant.Primary, (_, _) => StartNewConversation(), "plus", 230, "Yeni sohbet oturumu başlat");
        btnNew.Dock = DockStyle.Top;
        btnNew.Height = 34;

        var lblHist = new LabelControl
        {
            Text = "SOHBET GEÇMİŞİ",
            Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
            Dock = DockStyle.Top,
            Padding = new Padding(0, 12, 0, 6)
        };
        _lstHistory.Dock = DockStyle.Fill;
        _lstHistory.DisplayMember = "Title";
        _lstHistory.ItemHeight = 28;
        _lstHistory.SelectedIndexChanged += (_, _) =>
        {
            if (_lstHistory.SelectedItem is ChatConversation selected && selected.Id != _activeConversation.Id)
            {
                _activeConversation = selected;
                RenderAllMessages();
            }
        };

        var quickBox = new GroupControl { Text = "Hızlı Sorular", Dock = DockStyle.Bottom, Height = 236, Padding = new Padding(8, 6, 8, 6) };
        var quickStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Color.Transparent
        };
        string[] quickQuestions =
        [
            "Kritik stoktaki ürünler hangileri?",
            "Bugünkü satış ve bu ayki kâr nedir?",
            "Hangi müşterilerin borcu var?",
            "205/55R16 stokta bulunuyor mu?",
            "Depoların stok durumları nasıl?",
            "Treadix'te satış nasıl yapılır?"
        ];
        for (var i = 0; i < quickQuestions.Length; i++)
        {
            quickStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / quickQuestions.Length));
            var qText = quickQuestions[i];
            var btn = new SimpleButton
            {
                Text = qText,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 4)
            };
            TreadixButtonStyles.ApplyStyle(btn, ButtonVariant.Ghost);
            btn.Appearance.Font = new Font("Segoe UI", 8.5f);
            btn.Appearance.TextOptions.HAlignment = global::DevExpress.Utils.HorzAlignment.Near;
            btn.Appearance.TextOptions.Trimming = global::DevExpress.Utils.Trimming.EllipsisCharacter;
            btn.ToolTip = qText;
            btn.Click += async (_, _) => { _txtInput.Text = qText; await SendCurrentPromptAsync(); };
            quickStack.Controls.Add(btn, 0, i);
        }
        quickBox.Controls.Add(quickStack);

        leftPanel.Controls.Add(_lstHistory);
        leftPanel.Controls.Add(lblHist);
        leftPanel.Controls.Add(btnNew);
        leftPanel.Controls.Add(quickBox);
        split.Panel1.Controls.Add(leftPanel);

        // ── Right Panel: Header + Scrollable Card Feed + Multi-line Input ──
        var rightHeader = GridStyleHelper.CreateToolbarPanel(50);
        var hdrFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };

        _lblHealth.AutoSizeMode = LabelAutoSizeMode.Default;
        _lblHealth.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        _lblHealth.Margin = new Padding(0, 6, 12, 0);
        _lblHealth.Text = "Ollama kontrol ediliyor...";

        _cmbModels.Width = 170;
        _cmbModels.Properties.Items.Add(_preferences.Current.OllamaModel);
        _cmbModels.Text = _preferences.Current.OllamaModel;
        _cmbModels.SelectedIndexChanged += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_cmbModels.Text))
            {
                _preferences.Current.OllamaModel = _cmbModels.Text.Trim();
                _preferences.Save();
            }
        };

        hdrFlow.Controls.Add(_lblHealth);
        hdrFlow.Controls.Add(new LabelControl { Text = "Model:", Margin = new Padding(4, 6, 4, 0) });
        hdrFlow.Controls.Add(_cmbModels);
        hdrFlow.Controls.Add(TreadixButtonStyles.CreateButton("Bağlantıyı Test Et", ButtonVariant.Secondary, async (s, _) =>
            await TreadixButtonStyles.RunAsync((SimpleButton)s!, CheckOllamaHealthAsync, "Test ediliyor...", false), "refresh", 142, "Yerel Ollama bağlantısını kontrol et"));
        rightHeader.Controls.Add(hdrFlow);

        _messagesScrollHost.Dock = DockStyle.Fill;
        _messagesScrollHost.AutoScroll = true;
        _messagesScrollHost.HorizontalScroll.Enabled = false;
        _messagesScrollHost.HorizontalScroll.Visible = false;
        _messagesScrollHost.Padding = new Padding(14, 10, 14, 10);

        _messagesFlow.Dock = DockStyle.Top;
        _messagesFlow.AutoSize = true;
        _messagesFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _messagesFlow.FlowDirection = FlowDirection.TopDown;
        _messagesFlow.WrapContents = false;
        _messagesFlow.BackColor = Color.Transparent;

        _messagesScrollHost.Controls.Add(_messagesFlow);
        _messagesScrollHost.SizeChanged += (_, _) => ResizeMessageCards();

        var inputPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 108, BorderStyle = BorderStyles.Simple, Padding = new Padding(12, 6, 12, 10) };
        _lblTyping.Dock = DockStyle.Top;
        _lblTyping.Height = 20;
        _lblTyping.Font = new Font("Segoe UI", 8.4f, FontStyle.Italic);
        _lblTyping.Text = "Enter: Gönder  •  Shift+Enter: Yeni satır  •  Salt okunur, yetki kontrollü yerel veri erişimi";

        _txtInput.Dock = DockStyle.Fill;
        _txtInput.Properties.Appearance.Font = new Font("Segoe UI", 9.8f);
        _txtInput.Properties.NullValuePrompt = "Treadix verileri hakkında sorunuzu yazın (örn: Bu ayki brüt kâr ne kadar?)...";
        _txtInput.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtInput, "Enter ile gönderin, Shift+Enter ile alt satıra geçin");
        _txtInput.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                await SendCurrentPromptAsync();
            }
        };

        var btnCol = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 116, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(8, 0, 0, 0), BackColor = Color.Transparent };
        _btnSend = TreadixButtonStyles.CreateButton("Gönder", ButtonVariant.Primary, async (_, _) => await SendCurrentPromptAsync(), "send", 104, "Soruyu yerel AI asistana gönder (Enter)");
        _btnSend.Height = 34;
        _btnStop = TreadixButtonStyles.CreateButton("Durdur", ButtonVariant.Danger, (_, _) => _streamCts?.Cancel(), "stop", 104, "Devam eden yanıt akışını durdur");
        _btnStop.Height = 30;
        _btnStop.Enabled = false;
        btnCol.Controls.Add(_btnSend);
        btnCol.Controls.Add(_btnStop);

        inputPanel.Controls.Add(_txtInput);
        inputPanel.Controls.Add(btnCol);
        inputPanel.Controls.Add(_lblTyping);

        split.Panel2.Controls.Add(_messagesScrollHost);
        split.Panel2.Controls.Add(rightHeader);
        split.Panel2.Controls.Add(inputPanel);

        Controls.Add(split);
        ApplyChatTheme();
    }

    protected override void OnThemeChanged(bool isDark)
    {
        ApplyChatTheme();
        RenderAllMessages();
    }

    private void ApplyChatTheme()
    {
        _messagesScrollHost.BackColor = ThemeManager.SurfaceCanvas;
        _lblTyping.Appearance.ForeColor = ThemeManager.TextMuted;
    }

    private string CurrentDataSourceLabel =>
        _preferences.Current.DemoMode ? "Akademik Demo (120 Ürün)" : "PostgreSQL Veritabanı";

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        var currentSource = CurrentDataSourceLabel;
        _conversations = (await _historyRepo.LoadAllAsync(ct)).ToList();

        // Veritabanı kaynağı değiştiyse eski sohbeti güncel doğrulama gibi açma; yeni sohbet başlat
        var matching = _conversations.FirstOrDefault(c => string.Equals(c.DataSourceLabel, currentSource, StringComparison.OrdinalIgnoreCase));
        if (matching is null)
        {
            StartNewConversation();
        }
        else
        {
            _activeConversation = matching;
            BindHistoryList();
            RenderAllMessages();
        }

        await CheckOllamaHealthAsync();
    }

    private async Task CheckOllamaHealthAsync()
    {
        using var scope = ScopeFactory.CreateScope();
        var ai = scope.ServiceProvider.GetRequiredService<IAiAssistantService>();
        var status = await ai.CheckHealthAsync(GetCurrentSettings());

        _lblHealth.Text = status.StatusMessage;
        _lblHealth.Appearance.ForeColor = status.IsReachable && status.SelectedModelAvailable
            ? ThemeManager.StatusSuccess
            : ThemeManager.StatusWarning;

        if (status.AvailableModels.Count > 0)
        {
            var cur = _cmbModels.Text;
            _cmbModels.Properties.Items.Clear();
            foreach (var m in status.AvailableModels) _cmbModels.Properties.Items.Add(m);
            _cmbModels.Text = string.IsNullOrWhiteSpace(cur) ? status.AvailableModels[0] : cur;
        }
    }

    private void StartNewConversation()
    {
        _activeConversation = new ChatConversation
        {
            Title = $"Yeni Sohbet ({DateTime.Now:HH:mm})",
            DataSourceLabel = CurrentDataSourceLabel
        };
        _conversations.Insert(0, _activeConversation);
        BindHistoryList();
        RenderAllMessages();
    }

    public async Task AskLiveQuestionForQaAsync(string prompt)
    {
        StartNewConversation();
        _txtInput.Text = prompt;
        await SendCurrentPromptAsync();
    }

    private void BindHistoryList()
    {
        _lstHistory.DataSource = null;
        _lstHistory.DataSource = _conversations;
        _lstHistory.SelectedItem = _activeConversation;
    }

    private async Task SendCurrentPromptAsync()
    {
        var prompt = _txtInput.Text.Trim();
        if (string.IsNullOrEmpty(prompt)) return;

        _txtInput.Text = string.Empty;
        if (_activeConversation.Messages.Count == 0)
        {
            _activeConversation.Title = prompt.Length > 34 ? prompt[..34] + "..." : prompt;
            BindHistoryList();
        }

        var userMsg = new ChatMessage { Role = "user", Content = prompt };
        var assistantMsg = new ChatMessage { Role = "assistant", Content = "Yanıt hazırlanıyor..." };
        _activeConversation.Messages.Add(userMsg);
        _activeConversation.Messages.Add(assistantMsg);
        RenderAllMessages();

        _streamCts?.Cancel();
        _streamCts = new CancellationTokenSource();
        _btnSend.Enabled = false;
        _btnStop.Enabled = true;
        _lblTyping.Text = "Treadix AI Asistan yerel modelden yanıt üretiyor...";

        var sb = new StringBuilder();
        try
        {
            if (Session.CurrentUser is null)
            {
                assistantMsg.Content = "Yetkisiz erişim: Aktif kullanıcı oturumu bulunamadı. Lütfen yeniden oturum açın.";
                RenderAllMessages();
                return;
            }

            using var scope = ScopeFactory.CreateScope();
            var ai = scope.ServiceProvider.GetRequiredService<IAiAssistantService>();
            var ctx = new ChatContext(Session.CurrentUser, "Treadix AI Asistan");

            await foreach (var chunk in ai.StreamReplyAsync(_activeConversation, prompt, ctx, GetCurrentSettings(), _streamCts.Token))
            {
                sb.Append(chunk);
                assistantMsg.Content = sb.ToString();
                if (_activeStreamBox is not null && _activeStreamCard is not null)
                {
                    RenderFormattedMarkdown(_activeStreamBox, assistantMsg.Content);
                    AdjustCardHeight(_activeStreamCard, _activeStreamBox);
                    ScrollToBottom();
                }
            }
        }
        catch (OperationCanceledException)
        {
            assistantMsg.Content = sb.Length > 0 ? sb + "\n[Yanıt kullanıcı tarafından durduruldu.]" : "[Yanıt durduruldu.]";
            RenderAllMessages();
        }
        catch (Exception ex)
        {
            assistantMsg.Content = $"Hata: {ex.Message}";
            RenderAllMessages();
        }
        finally
        {
            await _historyRepo.SaveConversationAsync(_activeConversation);
            if (!IsDisposed)
            {
                _btnSend.Enabled = true;
                _btnStop.Enabled = false;
                _lblTyping.Text = "Enter: Gönder  •  Shift+Enter: Yeni satır  •  Salt okunur, yetki kontrollü yerel veri erişimi";
            }
        }
    }

    private void RenderAllMessages()
    {
        _messagesFlow.SuspendLayout();
        _messagesFlow.Controls.Clear();
        _activeStreamBox = null;
        _activeStreamCard = null;

        var cardWidth = Math.Max(420, _messagesScrollHost.ClientSize.Width - 46);

        if (_activeConversation.Messages.Count == 0)
        {
            var welcome = BuildMessageCard(new ChatMessage
            {
                Role = "assistant",
                Content = "### Treadix AI Asistan'a Hoş Geldiniz\n" +
                          "Yerel **qwen3.5:4b** modeli ile internet bağlantısı olmadan çalışıyorum.\n\n" +
                          "**Gerçek Verilerle Sorabilecekleriniz:**\n" +
                          "* Kritik stok seviyesindeki ürünler ve depo dağılımları\n" +
                          "* Bugünkü satış, bu takvim ayı satış/kâr ve son 30 günlük özetler\n" +
                          "* Müşteri cari bakiyeleri ve lastik ebat (`205/55R16`) stok sorguları\n" +
                          "* Treadix kullanım kılavuzu (satış, transfer, şifreli yedekleme)"
            }, cardWidth);
            _messagesFlow.Controls.Add(welcome.Card);
        }
        else
        {
            foreach (var msg in _activeConversation.Messages)
            {
                var built = BuildMessageCard(msg, cardWidth);
                _messagesFlow.Controls.Add(built.Card);
                if (msg.Role == "assistant")
                {
                    _activeStreamCard = built.Card;
                    _activeStreamBox = built.BodyBox;
                }
            }
        }

        _messagesFlow.ResumeLayout(true);
        ScrollToBottom();
    }

    private (PanelControl Card, RichTextBox BodyBox) BuildMessageCard(ChatMessage msg, int availableWidth)
    {
        var isUser = msg.Role == "user";
        var cardBg = isUser ? ThemeManager.AccentSoftBg : ThemeManager.SurfacePanel;
        var stripeColor = isUser ? ThemeManager.StatusInfo : ThemeManager.AccentPrimary;

        var card = new PanelControl
        {
            Width = availableWidth,
            Margin = new Padding(isUser ? 48 : 0, 0, isUser ? 0 : 24, 10),
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(0),
            Appearance = { BackColor = cardBg, Options = { UseBackColor = true } }
        };

        var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = stripeColor };

        var header = new Panel { Dock = DockStyle.Top, Height = 28, Padding = new Padding(12, 4, 8, 2), BackColor = cardBg };
        var lblWho = new LabelControl
        {
            Text = isUser
                ? $"Siz  •  {msg.TimestampUtc.ToLocalTime():HH:mm}"
                : $"Treadix AI Asistan  •  {msg.TimestampUtc.ToLocalTime():HH:mm}  •  {_activeConversation.DataSourceLabel}",
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Default,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Appearance = { ForeColor = isUser ? ThemeManager.StatusInfo : ThemeManager.AccentPrimary }
        };
        header.Controls.Add(lblWho);

        if (!isUser)
        {
            var btnCopy = new SimpleButton { Text = "Kopyala", Width = 68, Height = 22, Dock = DockStyle.Right };
            btnCopy.Appearance.Font = new Font("Segoe UI", 8f);
            btnCopy.Click += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(msg.Content))
                {
                    Clipboard.SetText(msg.Content);
                    Notifications.Info("Kopyalandı", "Asistan yanıtı panoya kopyalandı.");
                }
            };
            header.Controls.Add(btnCopy);
        }

        var bodyBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = RichTextBoxScrollBars.None,
            BackColor = cardBg,
            ForeColor = ThemeManager.TextPrimary,
            Font = new Font("Segoe UI", 9.6f),
            WordWrap = true,
            DetectUrls = false
        };

        var bodyPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 2, 12, 10), BackColor = cardBg };
        bodyPad.Controls.Add(bodyBox);

        card.Controls.Add(bodyPad);
        card.Controls.Add(header);
        card.Controls.Add(stripe);

        RenderFormattedMarkdown(bodyBox, msg.Content);
        AdjustCardHeight(card, bodyBox);
        return (card, bodyBox);
    }

    private void RenderFormattedMarkdown(RichTextBox rtb, string markdown)
    {
        rtb.Clear();
        var lines = (markdown ?? string.Empty).Replace("\r\n", "\n").Split('\n');

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd();
            if (line.StartsWith("### ") || line.StartsWith("## ") || line.StartsWith("# "))
            {
                var heading = line.TrimStart('#', ' ');
                AppendStyled(rtb, heading + "\n", ThemeManager.AccentPrimary, 10.5f, FontStyle.Bold);
                continue;
            }

            // Gerçek Veriler / Yorum ayrım başlıkları
            var cleanCheck = line.Replace("**", "").Trim();
            if (cleanCheck.StartsWith("Gerçek Veriler", StringComparison.OrdinalIgnoreCase))
            {
                AppendStyled(rtb, "● " + cleanCheck + "\n", ThemeManager.StatusSuccess, 9.6f, FontStyle.Bold);
                continue;
            }
            if (cleanCheck.StartsWith("Yorum", StringComparison.OrdinalIgnoreCase) || cleanCheck.StartsWith("Öneri", StringComparison.OrdinalIgnoreCase))
            {
                AppendStyled(rtb, "▸ " + cleanCheck + "\n", ThemeManager.StatusInfo, 9.6f, FontStyle.Bold);
                continue;
            }

            if (line.TrimStart().StartsWith("* ") || line.TrimStart().StartsWith("- "))
            {
                var bulletContent = line.TrimStart()[2..].TrimStart();
                AppendStyled(rtb, "  • ", ThemeManager.AccentPrimary, 9.6f, FontStyle.Bold);
                AppendInlineBold(rtb, bulletContent);
                AppendStyled(rtb, "\n", ThemeManager.TextPrimary, 9.6f, FontStyle.Regular);
            }
            else
            {
                AppendInlineBold(rtb, line);
                AppendStyled(rtb, "\n", ThemeManager.TextPrimary, 9.6f, FontStyle.Regular);
            }
        }
    }

    private void AppendInlineBold(RichTextBox rtb, string text)
    {
        var lastIdx = 0;
        foreach (Match m in BoldRegex().Matches(text))
        {
            if (m.Index > lastIdx)
                AppendStyled(rtb, text[lastIdx..m.Index], ThemeManager.TextPrimary, 9.6f, FontStyle.Regular);
            AppendStyled(rtb, m.Groups[1].Value, ThemeManager.TextPrimary, 9.6f, FontStyle.Bold);
            lastIdx = m.Index + m.Length;
        }
        if (lastIdx < text.Length)
            AppendStyled(rtb, text[lastIdx..].Replace("`", ""), ThemeManager.TextPrimary, 9.6f, FontStyle.Regular);
    }

    private static void AppendStyled(RichTextBox rtb, string text, Color color, float size, FontStyle style)
    {
        rtb.SelectionStart = rtb.TextLength;
        rtb.SelectionLength = 0;
        rtb.SelectionColor = color;
        rtb.SelectionFont = new Font("Segoe UI", size, style);
        rtb.AppendText(text);
    }

    private static void AdjustCardHeight(PanelControl card, RichTextBox bodyBox)
    {
        var textWidth = Math.Max(260, card.Width - 36);
        var measured = TextRenderer.MeasureText(
            bodyBox.Text + "\n",
            new Font("Segoe UI", 9.8f),
            new Size(textWidth, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        card.Height = Math.Clamp(measured.Height + 48, 76, 900);
    }

    private void ResizeMessageCards()
    {
        var cardWidth = Math.Max(420, _messagesScrollHost.ClientSize.Width - 46);
        foreach (Control ctrl in _messagesFlow.Controls)
        {
            if (ctrl is PanelControl card)
            {
                card.Width = cardWidth;
                var rtb = card.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<RichTextBox>()).FirstOrDefault();
                if (rtb is not null) AdjustCardHeight(card, rtb);
            }
        }
    }

    private void ScrollToBottom()
    {
        _messagesScrollHost.VerticalScroll.Value = _messagesScrollHost.VerticalScroll.Maximum;
        _messagesScrollHost.PerformLayout();
    }

    private AiAssistantSettings GetCurrentSettings() => new(
        _preferences.Current.OllamaBaseUrl,
        string.IsNullOrWhiteSpace(_cmbModels.Text) ? _preferences.Current.OllamaModel : _cmbModels.Text.Trim(),
        _preferences.Current.OllamaTimeoutSeconds,
        _preferences.Current.AiAssistantEnabled);
}
