import { expect, test, vi } from "vitest";
import { DEMO, heading, openAs } from "../test/app";
import { screen } from "@testing-library/react";

// Chrome answers a promise from scrollTo. An effect that returned it broke every change of page.
test("moves between pages when scrollTo answers a promise", async () => {
  vi.spyOn(window, "scrollTo").mockImplementation(() => Promise.resolve());
  const user = await openAs(DEMO.student, "/dashboard");
  await user.click(await screen.findByRole("link", { name: "السجل الأكاديمي", current: false }));
  expect(await heading("السجل الأكاديمي")).toBeVisible();
  expect(window.scrollTo).toHaveBeenCalledTimes(2);
});
