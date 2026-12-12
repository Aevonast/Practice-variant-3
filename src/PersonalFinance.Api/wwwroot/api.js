export async function api(path, { method = "GET", data, signal } = {}) {
    const response = await fetch("/api/" + path, {
        method,
        signal,
        headers: data === undefined ? undefined : { "Content-Type": "application/json" },
        body: data === undefined ? undefined : JSON.stringify(data)
    });

    if (!response.ok) {
        const problem = await response.json().catch(() => ({}));
        const fieldErrors = Object.values(problem.errors ?? {}).flat();
        const message = fieldErrors.length
            ? fieldErrors.join(" ")
            : [problem.title, problem.detail].filter(Boolean).join(" ");
        throw new Error(message || "Сервис вернул ошибку " + response.status + ".");
    }

    if (response.status !== 204) {
        return response.json();
    }
}
