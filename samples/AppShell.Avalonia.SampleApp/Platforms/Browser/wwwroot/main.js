const splash = document.getElementById("splash");
const host = document.getElementById("out");
const message = splash.querySelector("#message");
const progress = splash.querySelector("progress");
const retry = splash.querySelector("a");
const russian = navigator.language.toLowerCase().split("-")[0] === "ru";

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
