using System.Data;
using System.Data.Common;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Repositories;
using HospitalManagementSystem.Utilities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagementSystem.Services;

public class BillService : IBillService
{
    private readonly IBillRepository _bills;
    private readonly IPaymentRepository _payments;
    private readonly IPatientRepository _patients;

    public BillService(IBillRepository bills, IPaymentRepository payments, IPatientRepository patients)
    {
        _bills = bills;
        _payments = payments;
        _patients = patients;
    }

    public Task<IReadOnlyList<BillListItem>> GetAllAsync()
        => _bills.ListWithNamesAsync();

    public async Task<IReadOnlyList<BillListItem>> SearchAsync(string? term)
    {
        return string.IsNullOrWhiteSpace(term)
            ? await _bills.ListWithNamesAsync()
            : await _bills.SearchWithNamesAsync(term.Trim());
    }

    public async Task<IReadOnlyList<SelectionOption>> GetPatientsAsync()
    {
        var patients = await _patients.ListAsync();
        return patients.Select(p => new SelectionOption(p.PatientId, p.FullName)).ToList();
    }

    public Task<IReadOnlyList<PaymentListItem>> GetPaymentsAsync(int billId)
        => _payments.ListForBillAsync(billId);

    public async Task<ServiceResult<Bill>> SaveAsync(Bill bill, bool isNew)
    {
        var validationError = Validate(bill);
        if (validationError is not null)
        {
            return ServiceResult<Bill>.Fail(validationError);
        }

        bill.ServiceDescription = bill.ServiceDescription.Trim();
        bill.TotalAmount = Math.Round(bill.TotalAmount, 2);

        try
        {
            if (!await _bills.PatientExistsAsync(bill.PatientId))
            {
                return ServiceResult<Bill>.Fail("The selected patient no longer exists.");
            }

            if (isNew)
            {
                var paid = 0m;
                bill.Status = ComputeStatus(bill.TotalAmount, paid);
                await _bills.AddAsync(bill);
            }
            else
            {
                var existing = await _bills.FindAsync(bill.BillId);
                if (existing is null)
                {
                    return ServiceResult<Bill>.Fail(
                        "This bill no longer exists - it may have been deleted by another user.");
                }

                var paid = await _payments.SumForBillAsync(bill.BillId);
                if (paid > 0 && existing.PatientId != bill.PatientId)
                {
                    return ServiceResult<Bill>.Fail(
                        "The patient cannot be changed on a bill that already has payments.");
                }

                if (bill.TotalAmount < paid)
                {
                    return ServiceResult<Bill>.Fail(
                        $"The total cannot be lower than the amount already paid ({paid:N2}).");
                }

                existing.PatientId = bill.PatientId;
                existing.ServiceDescription = bill.ServiceDescription;
                existing.TotalAmount = bill.TotalAmount;
                existing.BillDate = bill.BillDate;
                existing.Status = ComputeStatus(existing.TotalAmount, paid);
            }

            await _bills.SaveChangesAsync();
            AppLogger.Audit(isNew ? "Bill.Create" : "Bill.Update",
                $"billId={bill.BillId} patientId={bill.PatientId} total={bill.TotalAmount:F2}");
            return ServiceResult<Bill>.Ok(bill);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<Bill>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult<Bill>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> DeleteAsync(int billId)
    {
        try
        {
            var bill = await _bills.FindAsync(billId);
            if (bill is null)
            {
                return ServiceResult.Fail("This bill no longer exists.");
            }

            var paymentCount = await _bills.CountPaymentsAsync(billId);
            if (paymentCount > 0)
            {
                var paid = await _payments.SumForBillAsync(billId);
                return ServiceResult.Fail(
                    "This bill cannot be deleted because it has payment history:\n\n" +
                    $"  • Payments: {paymentCount}\n" +
                    $"  • Total paid: {paid:N2}");
            }

            _bills.Remove(bill);
            await _bills.SaveChangesAsync();
            AppLogger.Audit("Bill.Delete", $"billId={billId}");
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult<Payment>> AddPaymentAsync(Payment payment)
    {
        var validationError = ValidatePayment(payment);
        if (validationError is not null)
        {
            return ServiceResult<Payment>.Fail(validationError);
        }

        payment.AmountPaid = Math.Round(payment.AmountPaid, 2);

        try
        {
            await using var tx = await _bills.BeginTransactionAsync(IsolationLevel.RepeatableRead);

            var bill = await _bills.FindAsync(payment.BillId);
            if (bill is null)
            {
                return ServiceResult<Payment>.Fail("This bill no longer exists.");
            }

            var paid = await _payments.SumForBillAsync(bill.BillId);
            var outstanding = bill.TotalAmount - paid;

            if (payment.AmountPaid > outstanding)
            {
                return ServiceResult<Payment>.Fail(
                    $"The payment exceeds the outstanding balance ({outstanding:N2}).");
            }

            await _payments.AddAsync(payment);

            // Status is derived: the new payment may settle the bill fully.
            var newPaid = paid + payment.AmountPaid;
            bill.Status = ComputeStatus(bill.TotalAmount, newPaid);

            await _payments.SaveChangesAsync();
            await tx.CommitAsync();
            AppLogger.Audit("Payment.Add",
                $"paymentId={payment.PaymentId} billId={bill.BillId} amount={payment.AmountPaid:F2} method='{payment.PaymentMethod}'");
            return ServiceResult<Payment>.Ok(payment);
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult<Payment>.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult<Payment>.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public async Task<ServiceResult> VoidPaymentAsync(int paymentId)
    {
        if (!Permissions.CanVoidPayments)
        {
            return ServiceResult.Fail(Permissions.AdminOnly("void payments"));
        }

        try
        {
            await using var tx = await _bills.BeginTransactionAsync(IsolationLevel.RepeatableRead);

            var payment = await _payments.FindAsync(paymentId);
            if (payment is null)
            {
                return ServiceResult.Fail("This payment no longer exists.");
            }

            var bill = await _bills.FindAsync(payment.BillId);
            if (bill is null)
            {
                return ServiceResult.Fail("The parent bill no longer exists.");
            }

            var totalPaid = await _payments.SumForBillAsync(bill.BillId);
            var remainingPaid = Math.Max(0m, totalPaid - payment.AmountPaid);

            _payments.Remove(payment);
            bill.Status = ComputeStatus(bill.TotalAmount, remainingPaid);

            await _payments.SaveChangesAsync();
            await tx.CommitAsync();
            AppLogger.Audit("Payment.Void",
                $"paymentId={paymentId} billId={bill.BillId} amount={payment.AmountPaid:F2}");
            return ServiceResult.Ok();
        }
        catch (DbUpdateException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Database(ex));
        }
        catch (DbException ex)
        {
            return ServiceResult.Fail(DbErrorHelper.Connection(ex));
        }
    }

    public Task<BillReceiptDto?> GetReceiptAsync(int billId)
        => _bills.GetReceiptAsync(billId);

    // ------------------------------------------------------------------ rules

    /// <summary>The single source of truth for bill status.</summary>
    public static string ComputeStatus(decimal totalAmount, decimal paidAmount)
        => paidAmount >= totalAmount ? Bill.StatusPaid
            : paidAmount > 0 ? Bill.StatusPartial
            : Bill.StatusUnpaid;

    private static string? Validate(Bill b)
    {
        if (b.PatientId <= 0)
        {
            return "Please select a patient.";
        }

        if (string.IsNullOrWhiteSpace(b.ServiceDescription))
        {
            return "Service description is required.";
        }

        if (b.ServiceDescription.Trim().Length > 250)
        {
            return "Service description cannot exceed 250 characters.";
        }

        if (b.TotalAmount <= 0)
        {
            return "Total amount must be greater than 0.";
        }

        if (b.BillDate == default)
        {
            return "Bill date is required.";
        }

        if (b.BillDate.Year < 1900 || b.BillDate.Year > 2100)
        {
            return "Bill date must be between 1900 and 2100.";
        }

        return null;
    }

    private static string? ValidatePayment(Payment p)
    {
        if (p.BillId <= 0)
        {
            return "Select a bill first.";
        }

        if (p.AmountPaid <= 0)
        {
            return "Payment amount must be greater than 0.";
        }

        if (p.PaymentMethod is not (Payment.MethodCash or Payment.MethodCard or Payment.MethodBankTransfer))
        {
            return "Payment method must be Cash, Card or BankTransfer.";
        }

        if (p.PaymentDate == default
            || p.PaymentDate.Year < 1900
            || p.PaymentDate.Year > 2100)
        {
            return "Payment date must be between 1900 and 2100.";
        }

        if (p.ReferenceNumber is not null && p.ReferenceNumber.Trim().Length > 50)
        {
            return "Reference number cannot exceed 50 characters.";
        }

        return null;
    }
}
