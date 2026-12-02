import { SessionDraftContext } from "../session/SessionDraft";
import { loginPath } from "../routing/loginPath";
import { usePresentation } from "../presentation/context";
import { DocumentTitleScope } from "../hooks/useDocumentTitle";
import { useContext, useState, useSyncExternalStore } from "react";
import { useRoute } from "../routing/useRoute";
import { MissingPage } from "./MissingPage";
import { LoginScreen } from "./LoginScreen";
import { Dashboard } from "./Dashboard";
import { useSessionContext } from "../session/SessionContext";
import { SessionProvider } from "../session/SessionProvider";
import { Message, NoticeView } from "../presentation/Message";
const EndedSession = () => {
  const p = usePresentation();
  const draft = useContext(SessionDraftContext)?.text() ?? [];
  return (
    <main className="login-shell">
      <section className="login-card" aria-labelledby="ended-session-title">
        <h1 id="ended-session-title">{p.text("ui.sessionEnded")}</h1>
        <a className="login-link" href={loginPath(p.language)} target="_blank" rel="noopener">
          {p.text("ui.signIn")}
        </a>
        {draft.length === 0 ? null : (
          <section aria-label={p.text("ui.retainedDraft")}>
            <h2>{p.text("ui.retainedDraft")}</h2>
            {draft.map((text, index) => (
              <p className="retained-draft-text" key={index}>
                <bdi>{text}</bdi>
              </p>
            ))}
          </section>
        )}
      </section>
    </main>
  );
};

const SessionFeedback = () => {
  const { state, refresh, logout } = useSessionContext();
  if (state.kind === "ended") {
    return <EndedSession />;
  }
  if (state.kind === "loading") {
    return (
      <main className="loading" role="status">
        <Message id="ui.loadingSession" />
      </main>
    );
  }
  if (state.kind === "signingOut" && state.message === null) {
    return (
      <main className="loading" role="status">
        <Message id="ui.loadingSession" />
      </main>
    );
  }
  if (state.kind === "failure" || state.kind === "signingOut") {
    return (
      <main className="loading">
        <p role="alert">{state.message === null ? null : <NoticeView value={state.message} />}</p>
        <button
          type="button"
          onClick={() => void (state.kind === "signingOut" ? logout() : refresh())}
        >
          <Message id="ui.tryAgain" />
        </button>
      </main>
    );
  }
  return state.kind === "anonymous" ? <LoginScreen message={state.message} /> : null;
};
const browserOnline = () => navigator.onLine;
const observeConnectivity = (notify: () => void) => {
  window.addEventListener("online", notify);
  window.addEventListener("offline", notify);
  return () => {
    window.removeEventListener("online", notify);
    window.removeEventListener("offline", notify);
  };
};

const SessionContent = () => {
  const { state } = useSessionContext();
  const route = useRoute();
  const [established, setEstablished] = useState(false);
  const authenticated = state.kind === "authenticated";
  const online = useSyncExternalStore(observeConnectivity, browserOnline);
  const active = authenticated && online;
  if (authenticated && !established) {
    setEstablished(true);
  }
  return (
    <>
      {online ? null : (
        <p className="network-status" role="status">
          <Message id="ui.browserOffline" />
        </p>
      )}
      <div hidden={!active} inert={!active}>
        <DocumentTitleScope active={active}>
          {established &&
          state.kind !== "anonymous" &&
          state.kind !== "signingOut" &&
          state.kind !== "ended" ? (
            <Dashboard />
          ) : null}
        </DocumentTitleScope>
      </div>
      {online && !authenticated && route.screen === "missing" ? <MissingPage /> : null}
      {online && !authenticated && route.screen !== "missing" ? <SessionFeedback /> : null}
    </>
  );
};
export const App = () => (
  <SessionProvider>
    <SessionContent />
  </SessionProvider>
);
