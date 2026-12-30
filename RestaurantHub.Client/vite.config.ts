import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      "/api": {
        // Both API launch profiles listen on this loopback port.
        target: "http://localhost:5071",
        changeOrigin: true,
      },
    },
  },
});
