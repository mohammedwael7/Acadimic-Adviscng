import { screen, within } from "@testing-library/react";
import { beforeEach, expect, test } from "vitest";
import { reset } from "../mock/db";
import { DEMO, address, heading, open, openAs } from "../test/app";

beforeEach(reset);

const main = () => within(screen.getByRole("main"));
const preview = () => document.querySelectorAll("[data-preview]");

test("the first page is public and its button opens the login page", async () => {
  const user = open("/");
  await heading("كل ساعة تدرسها تقرّبك من التخرج");
  await user.click(within(screen.getByRole("banner")).getByRole("link", { name: "تسجيل الدخول" }));
  await heading("تسجيل دخول الطالب");
  expect(address()).toBe("/login");
});

test("each role has its own way in, and the later roles have none", async () => {
  const user = open("/");
  const row = main().getByRole("heading", { name: "المنسق ومدير النظام" }).closest("li");
  expect(within(row).getByText("المرحلة الثانية")).toBeVisible();
  expect(within(row).queryByRole("link")).toBeNull();

  expect(main().getByRole("link", { name: "دخول الطالب" })).toHaveAttribute("href", "/login");
  await user.click(main().getByRole("link", { name: "دخول المرشد" }));
  expect(address()).toBe("/advisor/login");
});

test("somebody already signed in goes straight to their portal", async () => {
  const user = await openAs(DEMO.advisor, "/");
  await user.click(within(screen.getByRole("banner")).getByRole("link", { name: "الدخول إلى حسابك" }));
  await heading("لوحة التحكم");
});

test("the hours of the degree are the 146 of Article 9", () => {
  open("/");
  const count = (code) => document.querySelectorAll(`.hours-arch .hour-${code}`).length;
  expect([count("UNIV"), count("COLL"), count("MAJOR")]).toEqual([8, 30, 108]);
  expect(screen.getByRole("img", { name: /146 ساعة معتمدة/ })).toBeVisible();
});

test("every feature of both roles opens its own preview", async () => {
  const user = open("/");
  for (const [viewer, features] of [
    ["للطالب", 8],
    ["للمرشد", 4],
  ]) {
    await user.click(screen.getByRole("tab", { name: viewer }));
    const buttons = main().getAllByRole("button");
    expect(buttons).toHaveLength(features);
    const seen = new Set();
    for (const button of buttons) {
      await user.click(button);
      expect(button).toHaveAttribute("aria-expanded", "true");
      expect(preview()).toHaveLength(1);
      seen.add(preview()[0].dataset.preview);
    }
    expect(seen.size).toBe(features);
  }
});
