import { useCallback, useEffect, useRef, useState } from "react";

// Minimal wrapper around the Fullscreen API. Returns a ref to attach to the
// element you want to expand, a boolean for the current state, and a toggle.
// Listens to `fullscreenchange` so the state stays in sync if the user
// presses Esc.
export function useFullscreen<T extends HTMLElement = HTMLElement>() {
  const ref = useRef<T | null>(null);
  const [isFullscreen, setIsFullscreen] = useState(false);

  useEffect(() => {
    if (typeof document === "undefined") return;
    const onChange = () => {
      setIsFullscreen(document.fullscreenElement === ref.current);
    };
    document.addEventListener("fullscreenchange", onChange);
    return () => document.removeEventListener("fullscreenchange", onChange);
  }, []);

  const toggle = useCallback(async () => {
    if (typeof document === "undefined") return;
    try {
      if (document.fullscreenElement === ref.current) {
        await document.exitFullscreen?.();
      } else if (ref.current) {
        await ref.current.requestFullscreen?.();
      }
    } catch {
      /* user denied or API unavailable — ignore */
    }
  }, []);

  return { ref, isFullscreen, toggle };
}
