import { Ratelimit } from "@upstash/ratelimit";
import { Redis } from "@upstash/redis";

const url = process.env.UPSTASH_REDIS_REST_URL;
const token = process.env.UPSTASH_REDIS_REST_TOKEN;

// Rate limiting is off when Upstash isn't configured, so the shop runs locally without it
const ratelimit =
  url && token
    ? new Ratelimit({
        redis: new Redis({ url, token }),
        limiter: Ratelimit.slidingWindow(15, "60 s"), // 15 requests per 60 seconds
      })
    : null;

export async function isRateLimited(ip: string): Promise<boolean> {
  if (!ratelimit) return false;

  try {
    return !(await ratelimit.limit(ip)).success;
  } catch (error) {
    // An Upstash outage shouldn't take logins and checkout down with it
    console.error("Rate limiting failed:", error);
    return false;
  }
}
