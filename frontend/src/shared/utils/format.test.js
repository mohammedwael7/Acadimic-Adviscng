import { expect, test } from "vitest";
import {
  cairoToIso,
  creditsText,
  dateText,
  dayOf,
  gpaText,
  levelName,
  outOfFive,
  semesterName,
  timeText,
  timeOf,
} from "./format";

test("writes dates in Arabic with the numbers of the design, in Cairo time", () => {
  expect(dateText("2026-09-15T22:30:00Z")).toBe("16 سبتمبر 2026"); // after midnight in Cairo
  expect(dateText("2027-01-14")).toBe("14 يناير 2027");
  expect(timeText("2026-09-15T07:00:00Z")).toBe("10:00 صباحًا");
  expect(timeText("2026-09-15T10:30:00Z")).toBe("1:30 مساءً");
  expect(dateText(null)).toBe("");
});

test("turns the date and time boxes into UTC and back, in summer and in winter time", () => {
  expect(cairoToIso("2026-09-18", "11:15")).toBe("2026-09-18T08:15:00.000Z");
  expect(cairoToIso("2026-12-18", "11:15")).toBe("2026-12-18T09:15:00.000Z");
  expect([dayOf("2026-09-18T08:15:00Z"), timeOf("2026-09-18T08:15:00Z")]).toEqual(["2026-09-18", "11:15"]);
});

test("counts the hours in correct Arabic", () => {
  expect([1, 2, 3, 6, 10, 18].map(creditsText)).toEqual([
    "ساعة واحدة",
    "ساعتان",
    "3 ساعات",
    "6 ساعات",
    "10 ساعات",
    "18 ساعة",
  ]);
});

test("names levels and semesters", () => {
  expect(levelName(3)).toBe("الثالث");
  expect(semesterName({ term: "First", academicYear: "2026/2027" })).toBe("الفصل الأول 2026 / 2027");
  expect(semesterName({ term: "Summer", academicYear: "2025/2026" })).toBe("الفصل الصيفي 2025 / 2026");
  expect(semesterName(null)).toBe("");
});

test("shows the average out of 5", () => {
  expect(gpaText(2.1)).toBe("2.10");
  expect(gpaText(null)).toBe("—");
  expect(outOfFive(2.1)).toBe("2.10 / 5.00");
  expect(outOfFive(null)).toBe("—");
});
