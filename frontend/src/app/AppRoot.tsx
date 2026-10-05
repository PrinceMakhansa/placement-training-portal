import { Outlet } from "react-router-dom";
import { Navbar } from "@/shared/layout/Navbar";
import { Ambient } from "@/shared/motion/Ambient";

export function AppRoot() {
  return (
    <div className="relative flex min-h-svh flex-col">
      <Ambient />
      <Navbar />
      <main className="flex-1">
        <Outlet />
      </main>
    </div>
  );
}
