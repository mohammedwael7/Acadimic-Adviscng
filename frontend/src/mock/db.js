// "داتا بيز" تجريبية للـ Mock: جداول backendData.json في الذاكرة
// بتتحفظ في localStorage عشان بوابة الطالب وبوابة المرشد يشوفوا نفس التغييرات
// (خطة تحسين من المرشد تظهر للطالب، طلب لقاء من الطالب يظهر للمرشد...)
import seed from "../data/backendData.json";

const KEY = `aams-mock-db-${seed.meta.version}`;

function load() {
  try {
    const saved = localStorage.getItem(KEY);
    if (saved) return JSON.parse(saved);
  } catch {
    // localStorage مش متاح أو البيانات بايظة: نبدأ من الملف
  }
  return structuredClone(seed);
}

export const db = load();

export function save() {
  try {
    localStorage.setItem(KEY, JSON.stringify(db));
  } catch {
    // مش مهم لو الحفظ فشل، البيانات لسه في الذاكرة
  }
}

// يرجّع البيانات لحالة الملف الأصلية (مفيد في التجربة)
export function resetDb() {
  localStorage.removeItem(KEY);
  window.location.reload();
}
if (typeof window !== "undefined") window.resetMockDb = resetDb;

export const nextId = (table, key) => Math.max(0, ...db[table].map((r) => r[key])) + 1;

// المستخدم الحالي في الـ Mock (بيتحدد عند الدخول)
const SESSION = "aams-mock-session";
export const session = {
  get: () => {
    try {
      return JSON.parse(localStorage.getItem(SESSION)) ?? {};
    } catch {
      return {};
    }
  },
  set: (v) => localStorage.setItem(SESSION, JSON.stringify(v)),
};
