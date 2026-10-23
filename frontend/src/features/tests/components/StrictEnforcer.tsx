import { useEffect, useRef } from "react";
import { useTestRunnerStore } from "../runner-store";
import type { ViolationType } from "../runner-types";

export function StrictEnforcer() {
  const { mode, submitResult, isSubmitting, isTimeUp, reportViolation } = useTestRunnerStore();
  const lastViolationTimeRef = useRef<number>(0);
  const isEnforcing = mode === "strict" && !submitResult && !isSubmitting && !isTimeUp;

  useEffect(() => {
    if (!isEnforcing) return;

    // Helper to debounce rapid firing (e.g., blur + visibilitychange firing together)
    const safeReportViolation = (type: ViolationType, requiresFullscreen = false) => {
      const now = Date.now();
      if (now - lastViolationTimeRef.current < 1500) {
        return;
      }
      lastViolationTimeRef.current = now;
      reportViolation(type, requiresFullscreen);
    };

    // 1. Initial request to enter fullscreen
    const enterFullscreen = () => {
      if (!document.fullscreenElement && document.documentElement.requestFullscreen) {
        document.documentElement.requestFullscreen().catch(() => {
          // May fail if user hasn't interacted with page yet
        });
      }
    };

    // Attempt fullscreen immediately on mount
    enterFullscreen();

    // Also request fullscreen on first user interaction if not already active
    const handleInitialUserGesture = () => {
      enterFullscreen();
      window.removeEventListener("click", handleInitialUserGesture);
      window.removeEventListener("keydown", handleInitialUserGesture);
    };
    window.addEventListener("click", handleInitialUserGesture);
    window.addEventListener("keydown", handleInitialUserGesture);

    // 2. Fullscreen exit detection
    const handleFullscreenChange = () => {
      if (!document.fullscreenElement) {
        safeReportViolation("fullscreen-exit", true);
      }
    };
    document.addEventListener("fullscreenchange", handleFullscreenChange);

    // 3. Tab switch / Visibility change detection
    const handleVisibilityChange = () => {
      if (document.hidden) {
        safeReportViolation("tab-switch", false);
      }
    };
    document.addEventListener("visibilitychange", handleVisibilityChange);

    // 4. Window blur (switching windows, dual-monitor focus loss)
    const handleWindowBlur = () => {
      safeReportViolation("tab-switch", false);
    };
    window.addEventListener("blur", handleWindowBlur);

    // 5. Copy, Cut, Paste prevention
    const handleCopy = (e: ClipboardEvent) => {
      e.preventDefault();
      e.stopPropagation();
      safeReportViolation("copy-attempt", false);
    };

    const handlePaste = (e: ClipboardEvent) => {
      e.preventDefault();
      e.stopPropagation();
      safeReportViolation("paste-attempt", false);
    };

    window.addEventListener("copy", handleCopy, { capture: true });
    window.addEventListener("cut", handleCopy, { capture: true });
    window.addEventListener("paste", handlePaste, { capture: true });

    // 6. Right-click context menu prevention
    const handleContextMenu = (e: MouseEvent) => {
      e.preventDefault();
      e.stopPropagation();
      safeReportViolation("context-menu", false);
    };
    window.addEventListener("contextmenu", handleContextMenu, { capture: true });

    // 7. Keydown shortcut blocking (Ctrl+C, Ctrl+V, F12, Ctrl+U, etc.)
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === "F12") {
        e.preventDefault();
        safeReportViolation("devtools", false);
        return;
      }

      if (e.ctrlKey || e.metaKey) {
        const key = e.key.toLowerCase();
        if (key === "c" || key === "x") {
          e.preventDefault();
          safeReportViolation("copy-attempt", false);
        } else if (key === "v") {
          e.preventDefault();
          safeReportViolation("paste-attempt", false);
        } else if (key === "u" || key === "s" || (e.shiftKey && (key === "i" || key === "j"))) {
          e.preventDefault();
          safeReportViolation("devtools", false);
        }
      }
    };
    window.addEventListener("keydown", handleKeyDown, { capture: true });

    // 8. DevTools window dimensions heuristic
    const handleResize = () => {
      const widthDiff = window.outerWidth - window.innerWidth;
      const heightDiff = window.outerHeight - window.innerHeight;
      if (widthDiff > 200 || heightDiff > 200) {
        safeReportViolation("devtools", false);
      }
    };
    window.addEventListener("resize", handleResize);

    return () => {
      window.removeEventListener("click", handleInitialUserGesture);
      window.removeEventListener("keydown", handleInitialUserGesture);
      document.removeEventListener("fullscreenchange", handleFullscreenChange);
      document.removeEventListener("visibilitychange", handleVisibilityChange);
      window.removeEventListener("blur", handleWindowBlur);
      window.removeEventListener("copy", handleCopy, { capture: true });
      window.removeEventListener("cut", handleCopy, { capture: true });
      window.removeEventListener("paste", handlePaste, { capture: true });
      window.removeEventListener("contextmenu", handleContextMenu, { capture: true });
      window.removeEventListener("keydown", handleKeyDown, { capture: true });
      window.removeEventListener("resize", handleResize);
    };
  }, [isEnforcing, reportViolation]);

  return null;
}
