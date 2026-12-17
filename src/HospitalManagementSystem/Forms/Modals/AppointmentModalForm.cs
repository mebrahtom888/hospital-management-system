using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Ui;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Forms.Modals;

/// <summary>
/// Modal dialog for booking, rescheduling, or viewing a historical appointment.
/// </summary>
public sealed class AppointmentModalForm : BaseModalForm
{
    private readonly IAppointmentService _service;
    private readonly AppointmentListItem? _existing;
    private readonly bool _isReadOnly;

    private readonly ComboBox _cboPatient = UiHelper.CreateComboBox();
    private readonly ComboBox _cboDoctor = UiHelper.CreateComboBox();
    private readonly DateTimePicker _dtpDate = UiHelper.CreateDatePicker();
    private readonly DateTimePicker _dtpTime = UiHelper.CreateDatePicker("HH:mm");
    private readonly Label _lblSlotStatus = new();
    private readonly ListBox _lstDoctorDaySlots = new();
    private readonly TextBox _txtNotes = UiHelper.CreateMultilineTextBox(500, 56);

    private bool _isBinding;
    private bool _loadingSchedule;
    private IReadOnlyList<DoctorSlotDto> _doctorSlots = Array.Empty<DoctorSlotDto>();

    public AppointmentModalForm(
        IAppointmentService service,
        IReadOnlyList<SelectionOption> patients,
        IReadOnlyList<SelectionOption> doctors,
        AppointmentListItem? existing = null,
        int? prefillPatientId = null)
        : base(
            existing is null
                ? "Book Appointment"
                : existing.Status != Appointment.StatusScheduled
                    ? $"Appointment #{existing.AppointmentId} ({existing.Status})"
                    : $"Edit Appointment #{existing.AppointmentId}",
            "Save",
            width: 480,
            readOnly: existing is not null && existing.Status != Appointment.StatusScheduled)
    {
        _service = service;
        _existing = existing;
        _isReadOnly = existing is not null && existing.Status != Appointment.StatusScheduled;

        _cboPatient.DisplayMember = nameof(SelectionOption.Name);
        _cboPatient.ValueMember = nameof(SelectionOption.Id);
        _cboPatient.DataSource = patients.ToList();

        _cboDoctor.DisplayMember = nameof(SelectionOption.Name);
        _cboDoctor.ValueMember = nameof(SelectionOption.Id);
        _cboDoctor.DataSource = doctors.ToList();
        _cboDoctor.SelectedIndexChanged += async (_, _) =>
        {
            if (!_isBinding) await LoadDoctorDayScheduleAsync();
        };

        _dtpDate.MinDate = new DateTime(1900, 1, 1);
        _dtpDate.MaxDate = new DateTime(2100, 12, 31);
        _dtpDate.ValueChanged += async (_, _) =>
        {
            if (!_isBinding) await LoadDoctorDayScheduleAsync();
        };

        _dtpTime.ShowUpDown = true;
        _dtpTime.ValueChanged += (_, _) => EvaluateSlotAvailability();

        _lblSlotStatus.AutoSize = true;
        _lblSlotStatus.MaximumSize = new Size(420, 0);
        _lblSlotStatus.Font = UiHelper.SmallBoldFont;
        _lblSlotStatus.Margin = new Padding(0, 4, 0, 2);

        _lstDoctorDaySlots.Dock = DockStyle.Fill;
        _lstDoctorDaySlots.Height = 72;
        _lstDoctorDaySlots.Font = UiHelper.SmallFont;
        _lstDoctorDaySlots.BorderStyle = BorderStyle.FixedSingle;
        _lstDoctorDaySlots.BackColor = AppTheme.SurfaceAlt;

        AddField("Patient *", _cboPatient);
        AddField("Doctor *", _cboDoctor);
        AddField("Date *", _dtpDate);
        AddField("Time *", _dtpTime);
        AddControlRow(_lblSlotStatus);
        AddField("Doctor Schedule on Date", _lstDoctorDaySlots);
        AddField("Notes", _txtNotes);

        _isBinding = true;
        try
        {
            if (existing is not null)
            {
                _cboPatient.SelectedValue = existing.PatientId;
                _cboDoctor.SelectedValue = existing.DoctorId;
                _dtpDate.Value = existing.AppointmentDateTime.Date;
                _dtpTime.Value = DateTime.Today.Add(existing.AppointmentDateTime.TimeOfDay);
                _txtNotes.Text = existing.Notes ?? string.Empty;
            }
            else
            {
                _cboPatient.SelectedIndex = -1;
                if (prefillPatientId is int pid)
                {
                    _cboPatient.SelectedValue = pid;
                }
                _cboDoctor.SelectedIndex = -1;
                _dtpDate.Value = DateTime.Today;
                _dtpTime.Value = new DateTime(2000, 1, 1, 9, 0, 0);
            }
        }
        finally
        {
            _isBinding = false;
        }

        if (_isReadOnly)
        {
            _cboPatient.Enabled = false;
            _cboDoctor.Enabled = false;
            _dtpDate.Enabled = false;
            _dtpTime.Enabled = false;
            _txtNotes.ReadOnly = true;
        }

        Shown += async (_, _) => await LoadDoctorDayScheduleAsync();
        FinalizeLayout(maxHeight: 680);
    }

    protected override async Task<bool> OnSubmitAsync()
    {
        var isNew = _existing is null;
        var dateTime = _dtpDate.Value.Date + _dtpTime.Value.TimeOfDay;
        var appointment = new Appointment
        {
            AppointmentId = _existing?.AppointmentId ?? 0,
            PatientId = _cboPatient.SelectedValue is int patientId ? patientId : 0,
            DoctorId = _cboDoctor.SelectedValue is int doctorId ? doctorId : 0,
            AppointmentDateTime = dateTime,
            Status = _existing?.Status ?? Appointment.StatusScheduled,
            Notes = _txtNotes.Text
        };

        if (appointment.PatientId > 0 && appointment.DoctorId > 0)
        {
            if (isNew && dateTime < DateTime.Now.AddMinutes(-5))
            {
                var confirmPast = MessageBox.Show(this,
                    $"The selected appointment time ({dateTime:yyyy-MM-dd HH:mm}) is in the past.\n\nSchedule it anyway?",
                    "Past Appointment Time", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirmPast != DialogResult.Yes) return false;
            }

            var overlap = await _service.FindPatientOverlapAsync(
                appointment.PatientId, dateTime, isNew ? 0 : appointment.AppointmentId);
            if (overlap is not null)
            {
                var confirmOverlap = MessageBox.Show(this,
                    $"This patient already has a Scheduled appointment nearby:\n\n" +
                    $"  • {overlap.AppointmentDateTime:yyyy-MM-dd HH:mm} with {overlap.PatientName}\n\n" +
                    "Book this appointment anyway?",
                    "Patient Schedule Overlap", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (confirmOverlap != DialogResult.Yes) return false;
            }
        }

        var result = await _service.SaveAsync(appointment, isNew);
        if (!result.Success)
        {
            ShowValidationError(result.ErrorMessage);
            return false;
        }

        return true;
    }

    private async Task LoadDoctorDayScheduleAsync()
    {
        if (_loadingSchedule) return;

        if (_cboDoctor.SelectedValue is not int doctorId || doctorId <= 0)
        {
            _doctorSlots = Array.Empty<DoctorSlotDto>();
            _lstDoctorDaySlots.Items.Clear();
            _lblSlotStatus.Text = string.Empty;
            return;
        }

        _loadingSchedule = true;
        try
        {
            _doctorSlots = await _service.GetDoctorDayScheduleAsync(doctorId, _dtpDate.Value.Date);
            _lstDoctorDaySlots.Items.Clear();

            if (_doctorSlots.Count == 0)
            {
                _lstDoctorDaySlots.Items.Add("No appointments scheduled on this date.");
            }
            else
            {
                foreach (var s in _doctorSlots)
                {
                    var marker = s.AppointmentId == _existing?.AppointmentId ? " (this)" : string.Empty;
                    _lstDoctorDaySlots.Items.Add($"{s.AppointmentDateTime:HH:mm}  ·  {s.PatientName}  [{s.Status}]{marker}");
                }
            }

            EvaluateSlotAvailability();
        }
        catch (Exception ex)
        {
            UiHelper.ShowUnexpectedError(this, "UI (AppointmentModalForm)", ex);
        }
        finally
        {
            _loadingSchedule = false;
        }
    }

    private void EvaluateSlotAvailability()
    {
        if (_cboDoctor.SelectedValue is not int doctorId || doctorId <= 0)
        {
            _lblSlotStatus.Text = string.Empty;
            return;
        }

        if (_isReadOnly)
        {
            _lblSlotStatus.Text = string.Empty;
            return;
        }

        var chosen = _dtpDate.Value.Date + _dtpTime.Value.TimeOfDay;
        var window = AppConfig.AppointmentConflictMinutes;

        var clash = _doctorSlots.FirstOrDefault(s =>
            s.Status == Appointment.StatusScheduled
            && s.AppointmentId != (_existing?.AppointmentId ?? 0)
            && Math.Abs((s.AppointmentDateTime - chosen).TotalMinutes) < window);

        if (clash is not null)
        {
            _lblSlotStatus.ForeColor = AppTheme.Danger;
            _lblSlotStatus.Text = $"Conflict: {clash.AppointmentDateTime:HH:mm} with {clash.PatientName} (< {window} min)";
        }
        else
        {
            _lblSlotStatus.ForeColor = AppTheme.Success;
            _lblSlotStatus.Text = $"Slot {chosen:HH:mm} is available.";
        }
    }
}
