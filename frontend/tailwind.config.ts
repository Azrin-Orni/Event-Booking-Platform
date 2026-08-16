import type { Config } from "tailwindcss";

const config: Config = {
  content: ["./app/**/*.{ts,tsx}", "./components/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        bg: "#0F1115",
        surface: "#171A21",
        surface2: "#1E222B",
        border: "#262B35",
        ink: "#EDEEF0",
        dim: "#9AA1AC",
        accent: "#E8B559",
        available: "#3DDC97",
        held: "#E8B559",
        booked: "#55606F",
        danger: "#E5484D",
      },
      fontFamily: {
        display: ["var(--font-display)"],
        body: ["var(--font-body)"],
      },
      borderRadius: {
        card: "10px",
      },
    },
  },
  plugins: [],
};
export default config;
