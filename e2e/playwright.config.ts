import { defineConfig, devices } from "@playwright/test";

export default defineConfig({
  testDir: "./tests",
  outputDir: "/tmp/playwright",
  workers: 1,
  timeout: 20_000,
  expect: { timeout: 5_000 },
  reporter: [["list"], ["junit", { outputFile: process.env.JUNIT_FILE ?? "/results/browser.xml" }]],
  use: {
    baseURL: process.env.BASE_URL ?? "http://localhost:3000",
    actionTimeout: 5_000,
    ...devices["Desktop Chrome"],
  },
});
