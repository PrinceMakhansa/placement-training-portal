import { createBrowserRouter, Navigate } from "react-router-dom";
import { AppRoot } from "@/app/AppRoot";
import { AdminLoginPage } from "@/features/admin/pages/AdminLoginPage";
import { AdminQuestionsPage } from "@/features/admin/pages/AdminQuestionsPage";
import { QuestionsBrowsePage } from "@/features/questions/pages/QuestionsBrowsePage";
import { ResourcesBrowsePage } from "@/features/resources/pages/ResourcesBrowsePage";
import { ResourceNewPage } from "@/features/resources/pages/ResourceNewPage";
import { ResourceReaderPage } from "@/features/resources/pages/ResourceReaderPage";
import { BookmarksPage } from "@/features/resources/pages/BookmarksPage";
import { LandingPage } from "@/features/landing/pages/LandingPage";
import { NotFoundPage } from "@/shared/layout/NotFoundPage";
import { PlaceholderPage } from "@/shared/layout/PlaceholderPage";

type StubRoute = {
  path: string;
  kicker: string;
  title: string;
  body: string;
};

const stubRoutes: StubRoute[] = [
  {
    path: "tests",
    kicker: "Practice",
    title: "Tests",
    body: "Timed aptitude and coding tests, scored as you go.",
  },
  {
    path: "tests/config",
    kicker: "Practice",
    title: "Test configuration",
    body: "Choose topics, difficulty and duration before you begin.",
  },
  {
    path: "tests/run/:attemptId",
    kicker: "Practice",
    title: "Test runner",
    body: "The focused test-taking view: one question at a time, with a timer.",
  },
  {
    path: "results/:attemptId",
    kicker: "Practice",
    title: "Results",
    body: "Your score, topic breakdown and the questions you missed.",
  },
  {
    path: "leaderboard",
    kicker: "Community",
    title: "Leaderboard",
    body: "See how you rank across recent attempts and daily streaks.",
  },
  {
    path: "daily",
    kicker: "Community",
    title: "Daily challenge",
    body: "One question a day, a streak to keep, and a quiet nudge to show up.",
  },
  {
    path: "contribute",
    kicker: "Community",
    title: "Contribute",
    body: "Suggest questions and resources, and help the bank grow.",
  },
  {
    path: "mock-interviews",
    kicker: "Interviews",
    title: "Mock interviews",
    body: "Self-evaluated interview sets that mirror real placement rounds.",
  },
];

export const router = createBrowserRouter([
  {
    path: "/",
    element: <AppRoot />,
    children: [
      {
        index: true,
        element: <LandingPage />,
      },
      {
        path: "questions",
        element: <QuestionsBrowsePage />,
      },
      {
        path: "resources",
        element: <ResourcesBrowsePage />,
      },
      {
        path: "resources/new",
        element: <ResourceNewPage />,
      },
      {
        path: "resources/:id",
        element: <ResourceReaderPage />,
      },
      {
        path: "me/bookmarks",
        element: <BookmarksPage />,
      },
      {
        path: "admin/login",
        element: <AdminLoginPage />,
      },
      {
        path: "admin/questions",
        element: <AdminQuestionsPage />,
      },
      {
        path: "admin",
        element: <Navigate to="/admin/questions" replace />,
      },
      ...stubRoutes.map((route) => ({
        path: route.path,
        element: (
          <PlaceholderPage
            kicker={route.kicker}
            title={route.title}
            body={route.body}
          />
        ),
      })),
      {
        path: "*",
        element: <NotFoundPage />,
      },
    ],
  },
]);

