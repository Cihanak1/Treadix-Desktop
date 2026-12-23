using DevExpress.XtraBars.Alerter;
using DevExpress.XtraEditors;

namespace Treadix.Desktop.DevExpress.Services;

public sealed class UiNotificationService
{
    private readonly AlertControl _alertControl = new();
    private Form? _ownerForm;

    public bool SuppressModalDialogs { get; set; }
    public List<(DateTime Time, string Title, string Message, string Level)> History { get; } = [];

    public void AttachOwner(Form owner)
    {
        _ownerForm = owner;
        _alertControl.AutoFormDelay = 3500;
        _alertControl.FormLocation = AlertFormLocation.BottomRight;
    }

    public void Info(string title, string message)
    {
        Record(title, message, "Bilgi");
        if (_ownerForm is { IsDisposed: false, IsHandleCreated: true })
            _alertControl.Show(_ownerForm, title, message);
    }

    public void Success(string title, string message)
    {
        Record(title, message, "Başarılı");
        if (_ownerForm is { IsDisposed: false, IsHandleCreated: true })
            _alertControl.Show(_ownerForm, title, message);
    }

    public void Warning(string title, string message)
    {
        Record(title, message, "Uyarı");
        if (_ownerForm is { IsDisposed: false, IsHandleCreated: true })
            _alertControl.Show(_ownerForm, title, message);
    }

    public void Error(string title, string message)
    {
        Record(title, message, "Hata");
        if (!SuppressModalDialogs && _ownerForm is { IsDisposed: false, IsHandleCreated: true })
            XtraMessageBox.Show(_ownerForm, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public bool Confirm(string title, string message)
    {
        var result = _ownerForm is { IsDisposed: false }
            ? XtraMessageBox.Show(_ownerForm, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            : XtraMessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        return result == DialogResult.Yes;
    }

    private void Record(string title, string message, string level)
    {
        History.Insert(0, (DateTime.Now, title, message, level));
        if (History.Count > 50)
            History.RemoveAt(History.Count - 1);
    }
}
