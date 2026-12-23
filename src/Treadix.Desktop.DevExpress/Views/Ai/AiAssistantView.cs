using System.Drawing;
using System.Text;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Treadix.AI.Contracts;
using Treadix.AI.Models;
using Treadix.AI.Services;
using Treadix.Desktop.DevExpress.Services;

namespace Treadix.Desktop.DevExpress.Views.Ai;

public sealed class AiAssistantView : BaseModuleControl
{
    private readonly UserPreferencesStore _preferences;
    private readonly ChatHistoryRepository _historyRepo;

    private readonly ListBoxControl _lstHistory = new();
    private readonly ComboBoxEdit _cmbModels = new();
    private readonly LabelControl _lblHealth = new();
    private readonly LabelControl _lblTyping = new();
    private readonly RichTextBox _rtbChat = new();
    private readonly MemoEdit _txtInput = new();
    private readonly SimpleButton _btnSend;
    private readonly SimpleButton _btnStop;
    private readonly SimpleButton _btnCopyLast;

    private List<ChatConversation> _conversations = [];
    private ChatConversation _activeConversation = new();
    private CancellationTokenSource? _streamCts;
    private string _lastAssistantReply = string.Empty;

    public override string ModuleTitle => "Treadix AI Asistan";
    public override string ModuleSubtitle => "Yerel Ollama (qwen3.5:4b) ile salt okunur, yetki kontrollü stok, satış ve finans asistanı";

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
            SplitterPosition = 250,
            FixedPanel = SplitFixedPanel.Panel1
        };

        // Left Panel: New Chat + History + Quick Prompts
        var leftPanel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10) };
        var btnNew = GridStyleHelper.CreateToolbarButton("+ Yeni Sohbet", (_, _) => StartNewConversation(), primary: true, width: 220);
        btnNew.Dock = DockStyle.Top;

        var lblHist = new LabelControl { Text = "SOHBET GEÇMİŞİ", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Dock = DockStyle.Top, Padding = new Padding(0, 10, 0, 4) };
        _lstHistory.Dock = DockStyle.Fill;
        _lstHistory.DisplayMember = "Title";
        _lstHistory.SelectedIndexChanged += (_, _) =>
        {
            if (_lstHistory.SelectedItem is ChatConversation selected && selected.Id != _activeConversation.Id)
            {
                _activeConversation = selected;
                RenderConversation();
            }
        };

        var quickBox = new GroupControl { Text = "Hızlı Örnek Sorular", Dock = DockStyle.Bottom, Height = 190, Padding = new Padding(6) };
        var quickFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.Transparent };
        string[] quickQuestions =
        [
            "Kritik stok seviyesindeki ürünler hangileri?",
            "Bugünkü satış toplamı ve bu ayki kâr ne kadar?",
            "Hangi müşterilerin borcu var?",
            "205/55R16 ebadı stokta bulunuyor mu?",
            "Depoların stok durumları nasıl?",
            "Treadix'te satış işlemi nasıl yapılır?"
        ];
        foreach (var q in quickQuestions)
        {
            var b = new SimpleButton { Text = q, Width = 205, Height = 26, Margin = new Padding(0, 0, 0, 4) };
            b.Appearance.TextOptions.HAlignment = global::DevExpress.Utils.HorzAlignment.Near;
            b.Click += async (_, _) => { _txtInput.Text = q; await SendCurrentPromptAsync(); };
            quickFlow.Controls.Add(b);
        }
        quickBox.Controls.Add(quickFlow);

        leftPanel.Controls.Add(_lstHistory);
        leftPanel.Controls.Add(lblHist);
        leftPanel.Controls.Add(btnNew);
        leftPanel.Controls.Add(quickBox);
        split.Panel1.Controls.Add(leftPanel);

        // Right Panel: Header + Chat Transcript + Input
        var rightHeader = GridStyleHelper.CreateToolbarPanel(48);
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
        hdrFlow.Controls.Add(GridStyleHelper.CreateToolbarButton("Bağlantıyı Test Et", async (_, _) => await CheckOllamaHealthAsync(), width: 124));
        _btnCopyLast = GridStyleHelper.CreateToolbarButton("Son Yanıtı Kopyala", (_, _) => CopyLastReply(), width: 132);
        hdrFlow.Controls.Add(_btnCopyLast);
        rightHeader.Controls.Add(hdrFlow);

        _rtbChat.Dock = DockStyle.Fill;
        _rtbChat.ReadOnly = true;
        _rtbChat.BorderStyle = BorderStyle.None;
        _rtbChat.Font = new Font("Segoe UI", 10f);
        _rtbChat.Padding = new Padding(12);

        var chatHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.Simple, Padding = new Padding(10) };
        chatHost.Controls.Add(_rtbChat);

        var inputPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 104, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 6, 10, 10) };
        _lblTyping.Dock = DockStyle.Top;
        _lblTyping.Height = 18;
        _lblTyping.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
        _lblTyping.Text = "Enter: Gönder  |  Shift+Enter: Yeni satır  |  Salt okunur veri erişimi aktiftir.";

        _txtInput.Dock = DockStyle.Fill;
        _txtInput.Properties.NullValuePrompt = "Treadix verileri hakkında bir soru sorun (örn: Kritik stoktaki ürünler hangileri?)...";
        _txtInput.Properties.NullValuePromptShowForEmptyValue = true;
        _txtInput.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                await SendCurrentPromptAsync();
            }
        };

        var btnCol = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 106, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(8, 0, 0, 0), BackColor = Color.Transparent };
        _btnSend = GridStyleHelper.CreateToolbarButton("Gönder", async (_, _) => await SendCurrentPromptAsync(), primary: true, width: 96);
        _btnStop = GridStyleHelper.CreateToolbarButton("Durdur", (_, _) => _streamCts?.Cancel(), width: 96);
        _btnStop.Enabled = false;
        btnCol.Controls.Add(_btnSend);
        btnCol.Controls.Add(_btnStop);

        inputPanel.Controls.Add(_txtInput);
        inputPanel.Controls.Add(btnCol);
        inputPanel.Controls.Add(_lblTyping);

        split.Panel2.Controls.Add(chatHost);
        split.Panel2.Controls.Add(rightHeader);
        split.Panel2.Controls.Add(inputPanel);

        Controls.Add(split);
        ApplyChatTheme(ThemeManager.IsDark);
    }

    protected override void OnThemeChanged(bool isDark) => ApplyChatTheme(isDark);

    private void ApplyChatTheme(bool isDark)
    {
        _rtbChat.BackColor = ThemeManager.SurfacePanel;
        _rtbChat.ForeColor = ThemeManager.TextPrimary;
        RenderConversation();
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        _conversations = (await _historyRepo.LoadAllAsync(ct)).ToList();
        if (_conversations.Count == 0)
        {
            StartNewConversation();
        }
        else
        {
            _activeConversation = _conversations[0];
            BindHistoryList();
            RenderConversation();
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
        _activeConversation = new ChatConversation { Title = $"Sohbet {DateTime.Now:dd.MM HH:mm}" };
        _conversations.Insert(0, _activeConversation);
        BindHistoryList();
        RenderConversation();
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
            _activeConversation.Title = prompt.Length > 32 ? prompt[..32] + "..." : prompt;
            BindHistoryList();
        }

        _activeConversation.Messages.Add(new ChatMessage { Role = "user", Content = prompt });
        var assistantMsg = new ChatMessage { Role = "assistant", Content = string.Empty };
        _activeConversation.Messages.Add(assistantMsg);
        RenderConversation();

        _streamCts?.Cancel();
        _streamCts = new CancellationTokenSource();
        _btnSend.Enabled = false;
        _btnStop.Enabled = true;
        _lblTyping.Text = "Treadix AI Asistan yerel modelden yanıt üretiyor...";

        var sb = new StringBuilder();
        try
        {
            using var scope = ScopeFactory.CreateScope();
            var ai = scope.ServiceProvider.GetRequiredService<IAiAssistantService>();
            var session = Session.CurrentUser ?? new Application.Contracts.UserSessionDto(1, "admin", "Yönetici", "Admin", new HashSet<string>(["Admin.*"]));
            var ctx = new ChatContext(session, "Treadix AI Asistan");

            await foreach (var chunk in ai.StreamReplyAsync(_activeConversation, prompt, ctx, GetCurrentSettings(), _streamCts.Token))
            {
                sb.Append(chunk);
                assistantMsg.Content = sb.ToString();
                AppendStreamChunk(chunk);
            }
        }
        catch (OperationCanceledException)
        {
            assistantMsg.Content = sb.Length > 0 ? sb + "\n[Yanıt kullanıcı tarafından durduruldu.]" : "[Yanıt durduruldu.]";
            RenderConversation();
        }
        catch (Exception ex)
        {
            assistantMsg.Content = $"Hata: {ex.Message}";
            RenderConversation();
        }
        finally
        {
            _lastAssistantReply = assistantMsg.Content;
            await _historyRepo.SaveConversationAsync(_activeConversation);
            if (!IsDisposed)
            {
                _btnSend.Enabled = true;
                _btnStop.Enabled = false;
                _lblTyping.Text = "Enter: Gönder  |  Shift+Enter: Yeni satır  |  Salt okunur veri erişimi aktiftir.";
            }
        }
    }

    private void RenderConversation()
    {
        _rtbChat.Clear();
        if (_activeConversation.Messages.Count == 0)
        {
            AppendColored("Treadix AI Asistan\n", ThemeManager.AccentPrimary, bold: true);
            AppendColored("Merhaba! Kritik stoklar, günlük/aylık satışlar, müşteri borçları, lastik ebat sorguları veya Treadix kullanımı hakkında soru sorabilirsiniz.\n", ThemeManager.TextSecondary, bold: false);
            return;
        }

        foreach (var msg in _activeConversation.Messages)
        {
            var isUser = msg.Role == "user";
            AppendColored(isUser ? $"Siz ({msg.TimestampUtc.ToLocalTime():HH:mm}):\n" : $"Treadix AI Asistan ({msg.TimestampUtc.ToLocalTime():HH:mm}):\n",
                isUser ? ThemeManager.StatusInfo : ThemeManager.AccentPrimary, bold: true);
            AppendColored(msg.Content + "\n\n", ThemeManager.TextPrimary, bold: false);
        }
        _rtbChat.SelectionStart = _rtbChat.TextLength;
        _rtbChat.ScrollToCaret();
    }

    private void AppendStreamChunk(string chunk)
    {
        _rtbChat.SelectionStart = _rtbChat.TextLength;
        _rtbChat.SelectionColor = ThemeManager.TextPrimary;
        _rtbChat.SelectionFont = new Font("Segoe UI", 10f, FontStyle.Regular);
        _rtbChat.AppendText(chunk);
        _rtbChat.ScrollToCaret();
    }

    private void AppendColored(string text, Color color, bool bold)
    {
        _rtbChat.SelectionStart = _rtbChat.TextLength;
        _rtbChat.SelectionColor = color;
        _rtbChat.SelectionFont = new Font("Segoe UI", 10f, bold ? FontStyle.Bold : FontStyle.Regular);
        _rtbChat.AppendText(text);
    }

    private void CopyLastReply()
    {
        if (string.IsNullOrWhiteSpace(_lastAssistantReply)) return;
        Clipboard.SetText(_lastAssistantReply);
        Notifications.Info("Kopyalandı", "Son asistan yanıtı panoya kopyalandı.");
    }

    private AiAssistantSettings GetCurrentSettings() => new(
        _preferences.Current.OllamaBaseUrl,
        string.IsNullOrWhiteSpace(_cmbModels.Text) ? _preferences.Current.OllamaModel : _cmbModels.Text.Trim(),
        _preferences.Current.OllamaTimeoutSeconds,
        _preferences.Current.AiAssistantEnabled);
}
