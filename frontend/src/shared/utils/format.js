const ZONE = "Africa/Cairo";
const LOCALE = "ar-EG-u-nu-latn";

const DATE = new Intl.DateTimeFormat(LOCALE, {
  timeZone: ZONE,
  day: "numeric",
  month: "long",
  year: "numeric",
});
const CLOCK = new Intl.DateTimeFormat("en-GB", {
  timeZone: ZONE,
  hour: "2-digit",
  minute: "2-digit",
  hourCycle: "h23",
});
const DAY = new Intl.DateTimeFormat("en-CA", {
  timeZone: ZONE,
  year: "numeric",
  month: "2-digit",
  day: "2-digit",
});

/** The API sends UTC, and everybody here lives in Cairo time. */
export const dateText = (iso) => (iso ? DATE.format(new Date(iso)) : "");

export function timeText(iso) {
  if (!iso) return "";
  const [hours, minutes] = CLOCK.format(new Date(iso)).split(":");
  return `${hours % 12 || 12}:${minutes} ${hours < 12 ? "صباحًا" : "مساءً"}`;
}

export const dateTimeText = (iso) => (iso ? `${dateText(iso)} · ${timeText(iso)}` : "");

/** For `<input type="date">` and `<input type="time">`. */
export const dayOf = (iso) => (iso ? DAY.format(new Date(iso)) : "");
export const timeOf = (iso) => (iso ? CLOCK.format(new Date(iso)) : "");

/** What the user typed is Cairo time, whatever the clock of the device says. */
export function cairoToIso(day, time) {
  const asUtc = new Date(`${day}T${time}:00Z`);
  const shown = new Date(`${dayOf(asUtc)}T${timeOf(asUtc)}:00Z`);
  return new Date(asUtc - (shown - asUtc)).toISOString();
}

export function creditsText(n) {
  if (n === 1) return "ساعة واحدة";
  if (n === 2) return "ساعتان";
  return n >= 3 && n <= 10 ? `${n} ساعات` : `${n} ساعة`;
}

export const LEVELS = [1, 2, 3, 4];
export const levelName = (level) => ["الأول", "الثاني", "الثالث", "الرابع"][level - 1] ?? "";

export const termName = (term) =>
  ({ First: "الفصل الأول", Second: "الفصل الثاني", Summer: "الفصل الصيفي" })[term] ?? "";
export const yearText = (year) => (year ?? "").replace("/", " / ");
export const semesterName = (semester) =>
  semester ? `${termName(semester.term)} ${yearText(semester.academicYear)}` : "";

export const gpaText = (gpa) => (gpa == null ? "—" : Number(gpa).toFixed(2));
/** Article 20: the average is out of 5. */
export const outOfFive = (gpa) => (gpa == null ? gpaText(gpa) : `${gpaText(gpa)} / 5.00`);
