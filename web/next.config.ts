import type { NextConfig } from "next";

// Where the C# API lives. Local default matches `dotnet run`; set API_BASE_URL when deployed.
const apiBaseUrl = process.env.API_BASE_URL ?? "http://localhost:5196";

const nextConfig: NextConfig = {
  reactCompiler: true,
  agentRules: false,
  // The browser calls /api/v1/... on this site, and Next forwards it to the API.
  // One origin for the browser means no CORS setup.
  async rewrites() {
    return [{ source: "/api/v1/:path*", destination: `${apiBaseUrl}/api/v1/:path*` }];
  },
  async headers() {
    return [
      { source: "/api/:path*", headers: [{ key: "X-Robots-Tag", value: "noindex, nofollow, noarchive" }] },
    ];
  },
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default nextConfig;
