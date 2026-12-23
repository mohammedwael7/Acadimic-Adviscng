import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterEach, beforeEach } from "vitest";

// jsdom has no layout, so these two do nothing here.
Element.prototype.scrollIntoView ??= () => {};
window.scrollTo = () => {};

beforeEach(() => localStorage.clear());
afterEach(cleanup);
