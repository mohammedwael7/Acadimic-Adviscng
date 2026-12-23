import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

export default defineConfig({
  plugins: [react()],
  test: {
    environment: "jsdom",
    setupFiles: "./src/test/setup.js",
    // The tests set the mock or the real transport themselves, so .env must not decide it.
    env: { VITE_USE_MOCK: "true", VITE_API_URL: "http://api.test" },
    restoreMocks: true,
    // The full-app tests render whole pages through the router.
    testTimeout: 15000,
  },
});
