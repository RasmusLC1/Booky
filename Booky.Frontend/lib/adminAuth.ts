import { headers } from "next/headers";
import { isValidPassword } from "./isValidPassword";

// Checks an HTTP Basic "Authorization" header against the admin login in .env
export async function isAdmin(authHeader: string | null): Promise<boolean> {
  const [scheme, encoded] = authHeader?.split(" ") ?? [];
  if (scheme?.toLowerCase() !== "basic" || !encoded) return false;

  const credentials = Buffer.from(encoded, "base64").toString();
  const separator = credentials.indexOf(":");
  if (separator < 0) return false;

  const expectedUser = process.env.ADMIN_USERNAME;
  const expectedHash = process.env.ADMIN_HASHED_PASSWORD;
  if (!expectedUser || !expectedHash) return false;

  return (
    credentials.slice(0, separator) === expectedUser &&
    (await isValidPassword(credentials.slice(separator + 1), expectedHash))
  );
}

// Server actions can be called from any URL, so the /admin middleware alone doesn't protect them
export async function requireAdmin(): Promise<void> {
  if (!(await isAdmin((await headers()).get("authorization")))) {
    throw new Error("Unauthorized");
  }
}
