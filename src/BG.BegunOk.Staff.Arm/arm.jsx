import React, { useEffect, useRef, useState } from "react";
import { createRoot } from "react-dom/client";
import "./style.css";

const employeesPath = "/api/staff/employees";
const sessionKey = "begunok.staff.accessToken";
const permissions = [
  ["orders.manage", "Управление заказами"],
  ["warehouse.manage", "Управление складом"]
];

async function request(path, { token, method = "GET", data, onExpired } = {}) {
  const headers = {};
  if (token) headers.Authorization = "Bearer " + token;
  if (data) headers["Content-Type"] = "application/json";
  const response = await fetch(path, { method, headers, body: JSON.stringify(data) });
  if (!response.ok) {
    if (response.status === 401 && onExpired) {
      onExpired();
      throw new Error("Сеанс истёк. Войдите снова.");
    }
    if (response.status === 403) throw new Error("Требуется доступ к кадровому АРМ.");
    const body = await response.json().catch(() => null);
    throw new Error(body?.message ?? "Запрос не выполнен. Попробуйте ещё раз.");
  }
  if (response.status !== 204) return response.json();
}

function ActionForm({ id, label, onAction, onMessage, children }) {
  const [pending, setPending] = useState(false);

  async function submit(event) {
    event.preventDefault();
    const form = event.currentTarget;
    setPending(true);
    onMessage("");
    try {
      await onAction(new FormData(form), form);
    } catch (error) {
      onMessage(error.message);
    } finally {
      setPending(false);
    }
  }

  return <form id={id} onSubmit={submit}>
    {children}
    <button disabled={pending}>{label}</button>
  </form>;
}

function PermissionFields({ selected = [] }) {
  return permissions.map(([value, label]) => (
    <label key={value}>
      <input type="checkbox" name="permissions" value={value}
        defaultChecked={selected.includes(value)} /> {label}
    </label>
  ));
}

function App() {
  const [token, setToken] = useState(() => sessionStorage.getItem(sessionKey));
  const activeToken = useRef(token);
  const [employees, setEmployees] = useState([]);
  const [message, setMessage] = useState("");

  function logout(text = "") {
    sessionStorage.removeItem(sessionKey);
    activeToken.current = null;
    setToken(null);
    setEmployees([]);
    setMessage(text);
  }

  function staffRequest(session, path, options) {
    return request(path, {
      ...options,
      token: session,
      onExpired: () => {
        if (activeToken.current === session) logout("Сеанс истёк. Войдите снова.");
      }
    });
  }

  useEffect(() => {
    const savedToken = activeToken.current;
    if (!savedToken) return;
    staffRequest(savedToken, employeesPath).then(list => {
      if (activeToken.current === savedToken) setEmployees(list);
    }).catch(error => {
      if (activeToken.current === savedToken) setMessage(error.message);
    });
  }, []);

  async function login(data) {
    const result = await request("/api/auth/login", {
      method: "POST", data: Object.fromEntries(data)
    });
    const list = await request(employeesPath, { token: result.accessToken });
    sessionStorage.setItem(sessionKey, result.accessToken);
    activeToken.current = result.accessToken;
    setEmployees(list);
    setToken(result.accessToken);
  }

  function staffMessage(text) {
    if (activeToken.current === token) setMessage(text);
  }

  async function createEmployee(data, form) {
    await staffRequest(token, employeesPath, {
      method: "POST",
      data: { email: data.get("email"), password: data.get("password"), permissions: data.getAll("permissions") }
    });
    form.reset();
    const list = await staffRequest(token, employeesPath);
    if (activeToken.current === token) setEmployees(list);
    staffMessage("Сотрудник создан.");
  }

  async function savePermissions(employee, data) {
    await staffRequest(token, employeesPath + "/" + employee.id + "/permissions", {
      method: "PUT", data: { permissions: data.getAll("permissions") }
    });
    staffMessage("Права сохранены. Для их применения сотруднику нужно войти снова.");
  }

  return <>
    <header><div className="shell"><strong>Бегунок</strong><span>Отдел кадров</span></div></header>
    <main className="shell">
      <p id="message" role="status" hidden={!message}>{message}</p>
      {token ? (
        <section id="workspace">
          <div className="toolbar">
            <h1>Сотрудники</h1>
            <button id="logout" type="button" onClick={() => logout()}>Выйти</button>
          </div>
          <div className="grid">
            <section className="panel">
              <h2>Права сотрудников</h2>
              <div id="employees">
                {employees.map(employee => (
                  <ActionForm key={employee.id} label="Сохранить права"
                    onAction={data => savePermissions(employee, data)} onMessage={staffMessage}>
                    <h3>{employee.email}{employee.permissions.includes("staff.manage") && " · отдел кадров"}</h3>
                    <PermissionFields selected={employee.permissions} />
                  </ActionForm>
                ))}
              </div>
            </section>
            <section className="panel">
              <h2>Новый сотрудник</h2>
              <ActionForm id="create-form" label="Создать" onAction={createEmployee} onMessage={staffMessage}>
                <label>Email <input name="email" type="email" maxLength={254} required /></label>
                <label>Пароль <input name="password" type="password" autoComplete="new-password"
                  minLength={8} maxLength={128} required /></label>
                <div id="new-permissions"><PermissionFields /></div>
              </ActionForm>
            </section>
          </div>
        </section>
      ) : (
        <section id="login" className="panel">
          <h1>Вход в кадровое АРМ</h1>
          <ActionForm id="login-form" label="Войти" onAction={login} onMessage={setMessage}>
            <label>Логин или email <input name="email" autoComplete="username" required /></label>
            <label>Пароль <input name="password" type="password" autoComplete="current-password" required /></label>
          </ActionForm>
        </section>
      )}
    </main>
  </>;
}

createRoot(document.getElementById("root")).render(<App />);
