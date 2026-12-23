// يعرض القيمة مع اللاحقة، أو نص فاضي لو القيمة مش موجودة
export const val = (v, suffix = "") => (v === undefined || v === null ? "" : `${v}${suffix}`);
