import { createBrowserRouter, Navigate } from "react-router-dom";
import { AppRoot } from "@/app/AppRoot";
import { AdminLoginPage } from "@/features/admin/pages/AdminLoginPage";
import { AdminOverviewPage } from "@/features/admin/pages/AdminOverviewPage";
import { AdminQuestionsPage } from "@/features/admin/pages/AdminQuestionsPage";
import { AdminReportsPage } from "@/features/admin/pages/AdminReportsPage";
import { QuestionsBrowsePage } from "@/features/questions/pages/QuestionsBrowsePage";
import { ResourcesBrowsePage } from "@/features/resources/pages/ResourcesBrowsePage";
import { ResourceNewPage } from "@/features/resources/pages/ResourceNewPage";
import { ResourceReaderPage } from "@/features/resources/pages/ResourceReaderPage";
import { BookmarksPage } from "@/features/resources/pages/BookmarksPage";
import { LandingPage } from "@/features/landing/pages/LandingPage";
import { TestConfigPage } from "@/features/tests/pages/TestConfigPage";
import { TestRunnerPage } from "@/features/tests/pages/TestRunnerPage";
import { ResultsPage } from "@/features/results/pages/ResultsPage";
import { DashboardPage } from "@/features/results/pages/DashboardPage";
import { LeaderboardPage } from "@/features/leaderboard/pages/LeaderboardPage";
import { DailyChallengePage } from "@/features/daily/pages/DailyChallengePage";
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
        path: "tests",
        element: <Navigate to="/tests/new" replace />,
      },
      {
        path: "tests/new",
        element: <TestConfigPage />,
      },
      {
        path: "tests/:id/run",
        element: <TestRunnerPage />,
      },
      {
        path: "attempts/:id/results",
        element: <ResultsPage />,
      },
      {
        path: "dashboard",
        element: <DashboardPage />,
      },
      {
        path: "leaderboard",
        element: <LeaderboardPage />,
      },
      {
        path: "daily",
        element: <DailyChallengePage />,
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
        path: "admin/reports",
        element: <AdminReportsPage />,
      },
      {
        path: "admin",
        element: <AdminOverviewPage />,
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
