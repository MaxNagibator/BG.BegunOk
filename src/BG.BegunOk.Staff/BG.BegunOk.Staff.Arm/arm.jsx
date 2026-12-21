import React, { useEffect, useRef, useState } from "react";
import { createRoot } from "react-dom/client";
import "./style.css";

const employeesPath = "/api/staff/employees";
const sessionKey = "begunok.staff.accessToken";
const permissions = [
  ["orders.manage", "Управление заказами"],
  ["orders.catalog.manage", "Управление каталогом заказов"],
  ["logistic.manage", "Диспетчеризация доставок"],
  ["logistic.courier", "Работа курьером"],
  ["logistic.picker", "Сборка заказов"],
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

function EmployeeDialog({ employee, onSave, onClose }) {
  const dialog = useRef(null);
  const [message, setMessage] = useState("");

  useEffect(() => {
    const element = dialog.current;
    element.showModal();
    return () => element.close();
  }, []);

  return <dialog ref={dialog} aria-labelledby="employee-dialog-title"
    onCancel={event => { event.preventDefault(); onClose(); }}>
    <h2 id="employee-dialog-title">{employee ? "Редактировать сотрудника" : "Новый сотрудник"}</h2>
    {employee && <p className="employee-email">{employee.email}</p>}
    <p className="dialog-message" role="status" hidden={!message}>{message}</p>
    <ActionForm label={employee ? "Сохранить" : "Создать"} onAction={onSave} onMessage={setMessage}>
      {!employee && <>
        <label>Логин (необязательно) <input name="login" maxLength={64} /></label>
        <label>Email <input name="email" type="email" maxLength={254} required /></label>
        <label>Пароль <input name="password" type="password" autoComplete="new-password"
          minLength={8} maxLength={128} required /></label>
      </>}
      <label>Фамилия <input name="lastName" maxLength={80} defaultValue={employee?.name?.lastName ?? ""} /></label>
      <label>Имя <input name="firstName" maxLength={80} defaultValue={employee?.name?.firstName ?? ""} /></label>
      <label>Отчество <input name="middleName" maxLength={80} defaultValue={employee?.name?.middleName ?? ""} /></label>
      <fieldset>
        <legend>Права доступа</legend>
        <PermissionFields selected={employee?.permissions} />
      </fieldset>
    </ActionForm>
    <button className="secondary dialog-close" type="button" onClick={onClose}>Закрыть</button>
  </dialog>;
}

function employeePermissions(employee) {
  const labels = permissions.filter(([value]) => employee.permissions.includes(value)).map(([, label]) => label);
  if (employee.permissions.includes("staff.manage")) labels.unshift("Отдел кадров");
  return labels.join(", ") || "Без дополнительных прав";
}


function ProfileDialog({ profile, onClose }) {
  const dialog = useRef(null);
  useEffect(() => {
    const element = dialog.current;
    element.showModal();
    return () => element.close();
  }, []);

  return <dialog ref={dialog} aria-labelledby="profile-title"
    onCancel={event => { event.preventDefault(); onClose(); }}>
    <h2 id="profile-title">Профиль</h2>
    <p className="employee-email">Email: {profile.email}</p>
    <dl>
      <dt>Фамилия</dt><dd>{profile.lastName || "—"}</dd>
      <dt>Имя</dt><dd>{profile.firstName || "—"}</dd>
      <dt>Отчество</dt><dd>{profile.middleName || "—"}</dd>
    </dl>
    <button className="secondary dialog-close" type="button" onClick={onClose}>Закрыть</button>
  </dialog>;
}

function App() {
  const [token, setToken] = useState(() => sessionStorage.getItem(sessionKey));
  const activeToken = useRef(token);
  const [identity, setIdentity] = useState(null);
  const [profile, setProfile] = useState(null);
  const [editor, setEditor] = useState(null);
  const [loading, setLoading] = useState(Boolean(token));
  const [employees, setEmployees] = useState([]);
  const [message, setMessage] = useState("");

  function logout(text = "") {
    sessionStorage.removeItem(sessionKey);
    activeToken.current = null;
    setToken(null);
    setIdentity(null);
    setProfile(null);
    setEmployees([]);
    setEditor(null);
    setLoading(false);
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
    staffRequest(savedToken, "/api/auth/me").then(account => {
      if (activeToken.current === savedToken) setIdentity(account);
    }).catch(error => {
      if (activeToken.current === savedToken) setMessage(error.message);
    });
    staffRequest(savedToken, employeesPath).then(list => {
      if (activeToken.current === savedToken) setEmployees(list);
    }).catch(error => {
      if (activeToken.current === savedToken) setMessage(error.message);
    }).finally(() => {
      if (activeToken.current === savedToken) setLoading(false);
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
    setIdentity(result);
    setToken(result.accessToken);
  }

  async function openProfile() {
    setMessage("");
    try {
      const account = await staffRequest(token, "/api/auth/me");
      if (activeToken.current === token) setProfile(account);
    } catch (error) {
      if (activeToken.current === token) setMessage(error.message);
    }
  }

  async function saveEmployee(data) {
    const selected = data.getAll("permissions");
    const name = {
      lastName: data.get("lastName").trim() || null,
      firstName: data.get("firstName").trim() || null,
      middleName: data.get("middleName").trim() || null
    };
    const employee = editor.employee;
    let created;

    if (employee) {
      await staffRequest(token, employeesPath + "/" + employee.id + "/permissions", {
        method: "PUT", data: { permissions: selected, name }
      });
    } else {
      created = await staffRequest(token, employeesPath, {
        method: "POST",
        data: { email: data.get("email"), login: data.get("login"), password: data.get("password"), permissions: selected, name }
      });
    }

    if (activeToken.current !== token) return;
    if (employee) {
      const updatedPermissions = employee.permissions.includes("staff.manage")
        ? [...selected, "staff.manage"] : selected;
      setEmployees(list => list.map(item => item.id === employee.id
        ? { ...item, permissions: updatedPermissions, name } : item));
    } else {
      setEmployees(list => [...list, created].sort((a, b) => a.email.localeCompare(b.email)));
    }
    setEditor(current => current === editor ? null : current);
    setMessage(employee ? "Данные сотрудника сохранены. Изменения прав применятся при следующем входе." : "Сотрудник создан.");
  }


  async function changeStatus(employee) {
    const disabled = !employee.disabled;
    if (disabled && !window.confirm("Заблокировать вход для " + employee.email + "?")) return;

    try {
      await staffRequest(token, employeesPath + "/" + employee.id + "/status", {
        method: "PUT", data: { disabled }
      });
      if (activeToken.current !== token) return;
      setEmployees(list => list.map(item => item.id === employee.id ? { ...item, disabled } : item));
      setMessage(disabled ? "Вход заблокирован." : "Вход восстановлен.");
    } catch (error) {
      if (activeToken.current === token) setMessage(error.message);
    }
  }

  return <>
    <header><div className="shell"><strong>Бегунок</strong><span>Отдел кадров</span></div></header>
    <main className="shell">
      <p id="message" role="status" hidden={!message}>{message}</p>
      {token ? (
        <section id="workspace">
          <div className="toolbar">
            <h1>Сотрудники</h1>
            <div className="toolbar-actions">
              <button type="button" disabled={loading} onClick={() => setEditor({})}>Добавить сотрудника</button>
              {identity && <button className="secondary signed-in" type="button" aria-haspopup="dialog"
                onClick={openProfile}>{identity.login || identity.email}</button>}
              <button className="secondary" id="logout" type="button" onClick={() => logout()}>Выйти</button>
            </div>
          </div>
          <div className="panel employee-list">
            {loading && <p role="status">Загрузка сотрудников…</p>}
            {!loading && employees.length === 0 && !message && <p>Список сотрудников пуст.</p>}
            {employees.length > 0 && <table>
              <thead><tr><th scope="col">Email</th><th scope="col">Логин</th><th scope="col">Права доступа</th><th scope="col">Статус</th><th scope="col">Действия</th></tr></thead>
              <tbody>
                {employees.map(employee => (
                  <tr key={employee.id}>
                    <td>{employee.email}</td>
                    <td>{employee.login || "—"}</td>
                    <td>{employeePermissions(employee)}</td>
                    <td>{employee.disabled ? 'Вход заблокирован' : 'Активен'}</td>
                    <td><button className="secondary" type="button"
                      aria-label={"Редактировать " + employee.email}
                      onClick={() => setEditor({ employee })}>Редактировать</button>
                      <button className="secondary" type="button" onClick={() => changeStatus(employee)}>
                        {employee.disabled ? "Восстановить вход" : "Заблокировать вход"}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>}
          </div>
          {profile && <ProfileDialog profile={profile} onClose={() => setProfile(null)} />}
          {editor && <EmployeeDialog employee={editor.employee} onSave={saveEmployee} onClose={() => setEditor(null)} />}
        </section>
      ) : (
        <section id="login" className="panel">
          <h1>Вход в кадровое АРМ</h1>
          <ActionForm id="login-form" label="Войти" onAction={login} onMessage={setMessage}>
            <label>Логин или email <input name="login" autoComplete="username" required /></label>
            <label>Пароль <input name="password" type="password" autoComplete="current-password" required /></label>
          </ActionForm>
        </section>
      )}
    </main>
  </>;
}

createRoot(document.getElementById("root")).render(<App />);
