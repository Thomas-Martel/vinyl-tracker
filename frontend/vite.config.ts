import solid from "@solidjs/vite-plugin";
import { defineConfig } from "vite";

export default defineConfig({
  plugins: [solid()],
  // @ui-sdk/core must not be pre-bundled, or @ui-sdk/solid loads a second copy (ui-sdk install docs).
  optimizeDeps: { exclude: ["@ui-sdk/core"] },
  server: {
    // The API runs on http://localhost:5000 in development (Properties/launchSettings.json).
    proxy: { "/api": "http://localhost:5000" },
  },
});
