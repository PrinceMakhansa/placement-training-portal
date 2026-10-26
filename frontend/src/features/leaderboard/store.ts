import { create } from "zustand";

type LeaderboardLiveState = {
  isLive: boolean;
  setLive: (isLive: boolean) => void;
};

export const useLeaderboardLiveStore = create<LeaderboardLiveState>()((set) => ({
  isLive: false,
  setLive: (isLive) => set({ isLive }),
}));
