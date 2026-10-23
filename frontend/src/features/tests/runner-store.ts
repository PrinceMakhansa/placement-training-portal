import { create } from "zustand";
import type {
  AttemptProgressResponse,
  SanitizedQuestion,
  StartAttemptResponse,
  SubmitAttemptResponse,
  TestCaseExecution,
} from "./runner-types";
import { runSampleCases, saveAnswer, submitAttempt } from "./runner-api";

type AnswerState = {
  selectedOptionIndex?: number | null;
  code?: string | null;
  language?: string | null;
};

type TestRunnerState = {
  attemptId: number | null;
  testId: number | null;
  mode: string;
  expiresAt: string | null;
  clockSkewMs: number;
  questions: SanitizedQuestion[];
  currentIndex: number;
  answers: Record<number, AnswerState>;
  markedForReview: number[];
  autosaveStatus: "idle" | "saving" | "saved" | "error";
  sampleResults: Record<number, TestCaseExecution[]>;
  isRunningSamples: boolean;
  isSubmitting: boolean;
  isTimeUp: boolean;
  submitResult: SubmitAttemptResponse | null;
  errorMessage: string | null;

  initFromStart: (data: StartAttemptResponse) => void;
  initFromProgress: (data: AttemptProgressResponse) => void;
  setCurrentIndex: (index: number) => void;
  toggleMarkForReview: (questionId: number) => void;
  selectOption: (questionId: number, index: number) => Promise<void>;
  updateCode: (questionId: number, code: string, language?: string) => void;
  changeLanguage: (questionId: number, language: string) => void;
  executeSampleCases: (questionId: number) => Promise<void>;
  submitTestAttempt: (autoSubmitted?: boolean) => Promise<SubmitAttemptResponse>;
};

let debounceTimer: ReturnType<typeof setTimeout> | null = null;

export const useTestRunnerStore = create<TestRunnerState>((set, get) => ({
  attemptId: null,
  testId: null,
  mode: "normal",
  expiresAt: null,
  clockSkewMs: 0,
  questions: [],
  currentIndex: 0,
  answers: {},
  markedForReview: [],
  autosaveStatus: "idle",
  sampleResults: {},
  isRunningSamples: false,
  isSubmitting: false,
  isTimeUp: false,
  submitResult: null,
  errorMessage: null,

  initFromStart: (data: StartAttemptResponse) => {
    const serverTimeMs = new Date(data.serverTime).getTime();
    const localTimeMs = Date.now();
    const clockSkewMs = serverTimeMs - localTimeMs;

    const initialAnswers: Record<number, AnswerState> = {};
    for (const q of data.questions) {
      if (q.type === "coding") {
        initialAnswers[q.id] = {
          code: q.starterCode ?? "",
          language: q.language ?? "python",
        };
      }
    }

    set({
      attemptId: data.attemptId,
      testId: data.testId,
      mode: data.mode,
      expiresAt: data.expiresAt,
      clockSkewMs,
      questions: data.questions,
      currentIndex: 0,
      answers: initialAnswers,
      markedForReview: [],
      autosaveStatus: "saved",
      sampleResults: {},
      isSubmitting: false,
      isTimeUp: false,
      submitResult: null,
      errorMessage: null,
    });
  },

  initFromProgress: (data: AttemptProgressResponse) => {
    const serverTimeMs = new Date(data.serverTime).getTime();
    const localTimeMs = Date.now();
    const clockSkewMs = serverTimeMs - localTimeMs;

    const answersMap: Record<number, AnswerState> = {};
    for (const q of data.questions) {
      if (q.type === "coding") {
        answersMap[q.id] = {
          code: q.starterCode ?? "",
          language: q.language ?? "python",
        };
      }
    }

    for (const ans of data.answers) {
      answersMap[ans.questionId] = {
        selectedOptionIndex: ans.selectedOptionIndex,
        code: ans.code ?? answersMap[ans.questionId]?.code ?? "",
        language: ans.language ?? answersMap[ans.questionId]?.language ?? "python",
      };
    }

    set({
      attemptId: data.attemptId,
      testId: data.testId,
      mode: "normal",
      expiresAt: data.expiresAt,
      clockSkewMs,
      questions: data.questions,
      currentIndex: 0,
      answers: answersMap,
      markedForReview: [],
      autosaveStatus: "saved",
      sampleResults: {},
      isSubmitting: false,
      isTimeUp: false,
      submitResult: null,
      errorMessage: null,
    });
  },

  setCurrentIndex: (index: number) => {
    const { questions } = get();
    if (index >= 0 && index < questions.length) {
      set({ currentIndex: index });
    }
  },

  toggleMarkForReview: (questionId: number) => {
    const { markedForReview } = get();
    const next = markedForReview.includes(questionId)
      ? markedForReview.filter((id) => id !== questionId)
      : [...markedForReview, questionId];
    set({ markedForReview: next });
  },

  selectOption: async (questionId: number, index: number) => {
    const { attemptId, answers } = get();
    const nextAnswers = {
      ...answers,
      [questionId]: {
        ...answers[questionId],
        selectedOptionIndex: index,
      },
    };
    set({ answers: nextAnswers, autosaveStatus: "saving" });

    if (!attemptId) return;

    try {
      await saveAnswer(attemptId, questionId, { selectedOptionIndex: index });
      set({ autosaveStatus: "saved" });
    } catch {
      set({ autosaveStatus: "error" });
    }
  },

  updateCode: (questionId: number, code: string, language?: string) => {
    const { attemptId, answers } = get();
    const currentLang = language ?? answers[questionId]?.language ?? "python";

    const nextAnswers = {
      ...answers,
      [questionId]: {
        ...answers[questionId],
        code,
        language: currentLang,
      },
    };

    set({ answers: nextAnswers, autosaveStatus: "saving" });

    if (debounceTimer) {
      clearTimeout(debounceTimer);
    }

    debounceTimer = setTimeout(async () => {
      if (!attemptId) return;
      try {
        await saveAnswer(attemptId, questionId, {
          code,
          language: currentLang,
        });
        set({ autosaveStatus: "saved" });
      } catch {
        set({ autosaveStatus: "error" });
      }
    }, 1500);
  },

  changeLanguage: (questionId: number, language: string) => {
    const { attemptId, answers } = get();
    const currentCode = answers[questionId]?.code ?? "";
    const nextAnswers = {
      ...answers,
      [questionId]: {
        ...answers[questionId],
        language,
      },
    };

    set({ answers: nextAnswers, autosaveStatus: "saving" });

    if (!attemptId) return;

    saveAnswer(attemptId, questionId, {
      code: currentCode,
      language,
    })
      .then(() => set({ autosaveStatus: "saved" }))
      .catch(() => set({ autosaveStatus: "error" }));
  },

  executeSampleCases: async (questionId: number) => {
    const { attemptId, answers } = get();
    if (!attemptId) return;

    const currentAnswer = answers[questionId];
    const code = currentAnswer?.code ?? "";
    const language = currentAnswer?.language ?? "python";

    set({ isRunningSamples: true });

    try {
      const results = await runSampleCases(attemptId, {
        questionId,
        code,
        language,
      });

      set((state) => ({
        isRunningSamples: false,
        sampleResults: {
          ...state.sampleResults,
          [questionId]: results,
        },
      }));
    } catch (err: unknown) {
      set({ isRunningSamples: false });
      throw err;
    }
  },

  submitTestAttempt: async (autoSubmitted = false) => {
    const { attemptId } = get();
    if (!attemptId) throw new Error("No active attempt found");

    set({ isSubmitting: true });

    try {
      const result = await submitAttempt(attemptId, autoSubmitted);
      set({
        isSubmitting: false,
        submitResult: result,
      });
      return result;
    } catch (err: unknown) {
      set({ isSubmitting: false });
      throw err;
    }
  },
}));
