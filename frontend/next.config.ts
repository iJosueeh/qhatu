import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  images: {
    remotePatterns: [
      { protocol: "https", hostname: "**.r2.dev" },
      { protocol: "https", hostname: "media.qhatu.pe" },
      { protocol: "https", hostname: "media.qhatu.local" },
      { protocol: "http", hostname: "localhost" },
    ],
  },
};

export default nextConfig;
