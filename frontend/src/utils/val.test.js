import { expect, test } from "vitest";
import { val } from "./val";

test("adds the suffix to a value, zero included", () => {
  expect(val(0, "%")).toBe("0%");
  expect(val("2.87")).toBe("2.87");
});

test("shows nothing for a missing value", () => {
  expect(val(null, "%")).toBe("");
  expect(val(undefined)).toBe("");
});
