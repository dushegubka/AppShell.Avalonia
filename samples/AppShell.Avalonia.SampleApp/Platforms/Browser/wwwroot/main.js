const splash = document.getElementById("splash");
const host = document.getElementById("out");
const message = splash.querySelector("#message");
const progress = splash.querySelector("progress");
const retry = splash.querySelector("a");
const query = new URLSearchParams(location.search);
const language = query.get("lang");
const russian = language === "ru" || (language !== "en" && navigator.language.toLowerCase().startsWith("ru"));

document.documentElement.lang = russian ? "ru" : "en";
message.textContent = russian ? "Загрузка Playground…" : "Loading playground…";
progress.setAttribute("aria-label", message.textContent);

const observer = new MutationObserver(() => {
    if (host.querySelector("canvas")) {
        observer.disconnect();
        splash.remove();
    }
});

try {
    const { dotnet } = await import("./_framework/dotnet.js");
    dotnet.withApplicationArguments(query.get("recipe") ?? "", document.documentElement.lang);
    await dotnet.create();
    observer.observe(host, { childList: true, subtree: true });
    await dotnet.runMain();
} catch (error) {
    observer.disconnect();
    console.error(error);
    progress.remove();
    message.textContent = russian ? "Не удалось загрузить Playground." : "Could not load the playground.";
    retry.textContent = russian ? "Попробовать снова" : "Try again";
    retry.hidden = false;
    document.body.append(splash);
}
