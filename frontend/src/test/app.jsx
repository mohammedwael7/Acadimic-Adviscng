import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, useLocation } from "react-router-dom";
import App from "../app/App";
import { api } from "../shared/api/client";
import { DEMO, reset } from "../mock/db";
import * as session from "../shared/api/session";
import { AuthProvider } from "../features/auth/AuthContext";

export { DEMO };

function Address() {
  const { pathname, search } = useLocation();
  return <output data-testid="address">{pathname + search}</output>;
}
export const address = () => screen.getByTestId("address").textContent;

/** Renders the whole app on the mock backend, at one address. */
export function open(path) {
  render(
    <MemoryRouter initialEntries={[path]}>
      <AuthProvider>
        <App />
        <Address />
      </AuthProvider>
    </MemoryRouter>,
  );
  return userEvent.setup();
}

/** Starts the demo again, signs one account in, and opens an address. */
export async function openAs(account, path, prepare) {
  reset();
  await signIn(account);
  await prepare?.();
  return open(path);
}

export async function signIn(account) {
  const { data } = await api.post(account.email ? "/auth/staff/login" : "/auth/student/login", account, {
    anonymous: true,
  });
  session.save(data);
}

export const heading = (name) => screen.findByRole("heading", { level: 1, name });
/** A card by its title. */
export const card = (name) => screen.findByRole("region", { name });
