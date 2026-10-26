import { useEffect, useRef } from "react";
import { Outlet, useLocation } from "react-router-dom";
import { Navbar } from "@/shared/layout/Navbar";
import { AuthDialog } from "@/features/session/components/AuthDialog";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import {
  gsap,
  prefersReducedMotion,
  ScrollTrigger,
  useGSAP,
} from "@/shared/motion/gsap";

export function AppRoot() {
  const rehydrate = useSessionStore((state) => state.rehydrate);
  const hasRehydrated = useRef(false);
  const shellRef = useRef<HTMLDivElement>(null);
  const { pathname } = useLocation();
  const isLanding = pathname === "/";
  const isRunner = pathname.includes("/run");

  useEffect(() => {
    if (hasRehydrated.current) {
      return;
    }
    hasRehydrated.current = true;
    void rehydrate();
  }, [rehydrate]);

  useEffect(() => {
    if (typeof document === "undefined" || !document.fonts) {
      return;
    }

    void document.fonts.ready.then(() => ScrollTrigger.refresh());
  }, []);

  useGSAP(
    () => {
      if (isRunner) {
        return;
      }

      const frame = shellRef.current?.querySelector<HTMLElement>("main > *");
      if (!frame) {
        return;
      }

      if (prefersReducedMotion()) {
        gsap.set(frame, { autoAlpha: 1, y: 0 });
        return;
      }

      gsap.fromTo(
        frame,
        { autoAlpha: 0, y: 10 },
        {
          autoAlpha: 1,
          y: 0,
          duration: 0.45,
          ease: "power2.out",
          clearProps: "transform",
          onComplete: () => ScrollTrigger.refresh(),
        },
      );
    },
    { dependencies: [pathname], scope: shellRef, revertOnUpdate: true },
  );

  return (
    <div ref={shellRef} className="relative flex min-h-svh flex-col">
      {!isLanding && !isRunner && <Navbar />}
      <main className="flex-1">
        <Outlet />
      </main>
      <AuthDialog />
    </div>
  );
}
