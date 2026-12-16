import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

export default defineConfig({
  plugins: [react()],
  server: {
    // Escuta somente em loopback (127.0.0.1), igual à API.
    host: "127.0.0.1",
    port: 5173,
    strictPort: true,
  },
});
