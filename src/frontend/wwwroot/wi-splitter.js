const bindings = new WeakMap();

export function attach(row, handle, list, callback) {
    const minimum = 25;
    const maximum = 80;
    let activePointer = null;
    let startX = 0;
    let startWidth = 0;
    let rowWidth = 0;
    let nextPercent = 0;

    const onPointerDown = event => {
        if ((event.pointerType === "mouse" && event.button !== 0) || row.dataset.split !== "true") return;

        const rowBounds = row.getBoundingClientRect();
        const listBounds = list.getBoundingClientRect();
        if (rowBounds.width <= 0) return;

        event.preventDefault();
        activePointer = event.pointerId;
        startX = event.clientX;
        startWidth = listBounds.width;
        rowWidth = rowBounds.width;
        nextPercent = startWidth / rowWidth * 100;
        handle.setPointerCapture(event.pointerId);
        handle.classList.add("is-dragging");
    };

    const onPointerMove = event => {
        if (event.pointerId !== activePointer) return;

        const minimumWidth = rowWidth * minimum / 100;
        const maximumWidth = rowWidth * maximum / 100;
        const width = Math.min(maximumWidth, Math.max(minimumWidth, startWidth + event.clientX - startX));
        nextPercent = width / rowWidth * 100;
        row.style.setProperty("--wi-list-size", `${nextPercent}%`);
        handle.setAttribute("aria-valuenow", String(Math.round(nextPercent)));
    };

    const finish = async event => {
        if (event.pointerId !== activePointer) return;

        activePointer = null;
        handle.classList.remove("is-dragging");
        if (handle.hasPointerCapture(event.pointerId)) handle.releasePointerCapture(event.pointerId);
        await callback.invokeMethodAsync("OnSplitChanged", nextPercent);
    };

    handle.addEventListener("pointerdown", onPointerDown);
    handle.addEventListener("pointermove", onPointerMove);
    handle.addEventListener("pointerup", finish);
    handle.addEventListener("pointercancel", finish);
    bindings.set(handle, () => {
        handle.removeEventListener("pointerdown", onPointerDown);
        handle.removeEventListener("pointermove", onPointerMove);
        handle.removeEventListener("pointerup", finish);
        handle.removeEventListener("pointercancel", finish);
    });
}

export function detach(handle) {
    bindings.get(handle)?.();
    bindings.delete(handle);
}
