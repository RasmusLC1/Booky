import { cookies } from "next/headers";

export const ADMIN_COOKIE = "booky_admin";

// Asks the API, so the shop never decides for itself who is an admin
export async function isAdmin(token: string | undefined): Promise<boolean> {
  if (!token) return false;

  try {
    const res = await fetch(`${process.env.API_URL}/api/admin/me`, {
      headers: {
        "X-Internal-Key": process.env.INTERNAL_API_KEY!,
        Authorization: `Bearer ${token}`,
      },
      cache: "no-store", // never reuse an old answer
    });
    return res.ok;
  } catch {
    return false; // API unavailable: keep the door closed
  }
}

export async function requireAdmin(): Promise<void> {
  const token = (await cookies()).get(ADMIN_COOKIE)?.value;
  if (!(await isAdmin(token))) throw new Error("Unauthorized");
}

// For every admin request to the API
export async function adminHeaders(): Promise<Record<string, string>> {
  const token = (await cookies()).get(ADMIN_COOKIE)?.value;
  if (!token) throw new Error("Unauthorized");

  return {
    "X-Internal-Key": process.env.INTERNAL_API_KEY!,
    Authorization: `Bearer ${token}`,
  };
}