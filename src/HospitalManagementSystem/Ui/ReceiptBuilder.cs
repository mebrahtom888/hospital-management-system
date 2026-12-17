using System.Net;
using System.Text;
using HospitalManagementSystem.Services;
using HospitalManagementSystem.Utilities;

namespace HospitalManagementSystem.Ui;

/// <summary>
/// Builds a clean, self-contained HTML billing receipt suitable for printing
/// from any browser or archiving.
/// </summary>
public static class ReceiptBuilder
{
    public static string BuildHtml(BillReceiptDto receipt)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\">");
        sb.AppendLine($"<title>Receipt - Bill #{receipt.BillId}</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:'Segoe UI',Arial,sans-serif;color:#212529;margin:32px;background:#f8f9fa;}");
        sb.AppendLine(".card{max-width:720px;margin:auto;background:#fff;border:1px solid #dee2e6;border-radius:8px;padding:28px;}");
        sb.AppendLine(".hdr{display:flex;justify-content:space-between;border-bottom:2px solid #193c78;padding-bottom:14px;margin-bottom:20px;}");
        sb.AppendLine(".brand{color:#193c78;font-size:20px;font-weight:700;}");
        sb.AppendLine(".muted{color:#6c757d;font-size:13px;}");
        sb.AppendLine(".meta{display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-bottom:20px;font-size:14px;}");
        sb.AppendLine("table{width:100%;border-collapse:collapse;margin-top:12px;font-size:14px;}");
        sb.AppendLine("th,td{border-bottom:1px solid #dee2e6;padding:10px 8px;text-align:left;}");
        sb.AppendLine("th{background:#f1f3f5;font-weight:600;}");
        sb.AppendLine(".num{text-align:right;}");
        sb.AppendLine(".totals{margin-top:18px;width:300px;margin-left:auto;font-size:14px;}");
        sb.AppendLine(".totals div{display:flex;justify-content:space-between;padding:4px 0;}");
        sb.AppendLine(".totals .bal{font-weight:700;font-size:16px;border-top:2px solid #212529;padding-top:8px;margin-top:4px;}");
        sb.AppendLine(".badge{display:inline-block;padding:3px 10px;border-radius:12px;font-size:12px;font-weight:700;background:#e8f0fe;color:#193c78;}");
        sb.AppendLine("@media print{body{background:#fff;margin:0;}.card{border:none;}}");
        sb.AppendLine("</style></head><body><div class=\"card\">");

        sb.AppendLine("<div class=\"hdr\"><div>");
        sb.AppendLine($"<div class=\"brand\">{Encode(AppConfig.HospitalName)}</div>");
        sb.AppendLine("<div class=\"muted\">Official Billing Receipt</div>");
        sb.AppendLine("</div><div style=\"text-align:right\">");
        sb.AppendLine($"<div><strong>Bill #{receipt.BillId}</strong></div>");
        sb.AppendLine($"<div class=\"badge\">{Encode(receipt.Status)}</div>");
        sb.AppendLine("</div></div>");

        sb.AppendLine("<div class=\"meta\">");
        sb.AppendLine($"<div><div class=\"muted\">Patient</div><strong>{Encode(receipt.PatientName)}</strong><br><span class=\"muted\">{Encode(receipt.PatientPhone)}</span></div>");
        sb.AppendLine($"<div><div class=\"muted\">Bill Date</div><strong>{receipt.BillDate:yyyy-MM-dd HH:mm}</strong><br><span class=\"muted\">Printed {DateTime.Now:yyyy-MM-dd HH:mm}</span></div>");
        sb.AppendLine("</div>");

        sb.AppendLine($"<p><strong>Service:</strong> {Encode(receipt.ServiceDescription)}</p>");

        sb.AppendLine("<table><thead><tr><th>Payment #</th><th>Date</th><th>Method</th><th>Reference</th><th class=\"num\">Amount</th></tr></thead><tbody>");
        if (receipt.Payments.Count == 0)
        {
            sb.AppendLine("<tr><td colspan=\"5\" class=\"muted\">No payments recorded yet.</td></tr>");
        }
        else
        {
            foreach (var p in receipt.Payments)
            {
                sb.AppendLine($"<tr><td>{p.PaymentId}</td><td>{p.PaymentDate:yyyy-MM-dd HH:mm}</td><td>{Encode(p.PaymentMethod)}</td><td>{Encode(p.ReferenceNumber ?? "-")}</td><td class=\"num\">{p.AmountPaid:N2}</td></tr>");
            }
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<div class=\"totals\">");
        sb.AppendLine($"<div><span>Total Billed</span><span>{receipt.TotalAmount:N2}</span></div>");
        sb.AppendLine($"<div><span>Total Paid</span><span>{receipt.PaidAmount:N2}</span></div>");
        sb.AppendLine($"<div class=\"bal\"><span>Outstanding Balance</span><span>{receipt.OutstandingBalance:N2}</span></div>");
        sb.AppendLine("</div>");

        sb.AppendLine("</div></body></html>");
        return sb.ToString();
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
