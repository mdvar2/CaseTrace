import { forwardToAuthApi } from "@/lib/auth-route";

export async function POST(request: Request) {
  return forwardToAuthApi(request, "register");
}