"use strict";

function validatePair(first, second, isValid, message) {
    const start = $(first);
    const end = $(second);
    if (!start.length || !end.length) return;

    function validate() {
        const invalid = start.val() && end.val() && !isValid(start.val(), end.val());
        end[0].setCustomValidity(invalid ? message : "");
    }

    start.add(end).on("input change", validate);
    validate();
}

validatePair("#Password", "#ConfirmPassword", (a, b) => a === b, "Parolalar eşleşmiyor.");
validatePair("#OpensAt", "#ClosesAt", (a, b) => a < b, "Bitiş saati başlangıçtan sonra olmalı.");
validatePair("#AppliedOn", "#NextDoseOn", (a, b) => a < b, "Sonraki doz uygulama tarihinden sonra olmalı.");

$("#load-report").on("click", function () {
    const button = $(this).prop("disabled", true);
    const report = $("#service-report").prop("hidden", true);
    const status = $("#report-status").text("Rapor hazırlanıyor…");
    const money = new Intl.NumberFormat("tr-TR", { style: "currency", currency: "TRY" });

    $.getJSON(button.data("url")).done(rows => {
        const body = report.find("tbody").empty();
        for (const row of rows) {
            const tr = $("<tr>").appendTo(body);
            $("<th>", { scope: "row" }).text(row.hizmet).appendTo(tr);
            for (const value of [row.randevuSayisi, row.tamamlananSayisi, money.format(row.ciroTl)]) {
                $("<td>").addClass("text-end").text(value).appendTo(tr);
            }
        }
        report.prop("hidden", !rows.length);
        status.text(rows.length ? rows.length + " hizmet listelendi." : "Henüz hizmet tanımlanmadı.");
        button.text("Raporu yenile");
    }).fail(xhr => {
        status.text(xhr.status === 401 ? "Oturumunuz sona erdi. Yeniden giriş yapın." : "Rapor alınamadı. Tekrar deneyin.");
    }).always(() => button.prop("disabled", false));
});
