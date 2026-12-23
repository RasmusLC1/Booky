import { NextRequest, NextResponse } from "next/server";
import { isAdmin } from "./lib/adminAuth";
import { isRateLimited } from "./lib/rateLimit";

export async function middleware(req: NextRequest) {
  const { pathname } = req.nextUrl;

  // The admin area uses the browser's built-in login
  if (pathname === "/admin" || pathname.startsWith("/admin/")) {
    if (await isAdmin(req.headers.get("authorization"))) return;

    return new NextResponse("Unauthorized", {
      status: 401,
      headers: { "WWW-Authenticate": "Basic" },
    });
  }

  // Only submissions are limited (logins, sign-ups, password resets, orders), not page views
  if (req.method === "POST") {
    const ip =
      req.headers.get("x-forwarded-for")?.split(",")[0]?.trim() || "127.0.0.1";

    if (await isRateLimited(ip)) {
      return NextResponse.json(
        { error: "Too many requests. Please try again later." },
        { status: 429, headers: { "Retry-After": "60" } }
      );
    }
  }
}

export const config = {
  matcher: [
    "/admin",
    "/admin/:path*",
    "/login",
    "/signup",
    "/requestpasswordreset",
    "/passwordreset",
    "/orders",
    "/api/auth/callback/:path*",
    "/api/orders/:path*",
  ],
};
