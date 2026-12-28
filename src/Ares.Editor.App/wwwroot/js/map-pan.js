// The top-down spawner map: the wheel zooms, dragging pans, and dragging the selected marker moves it.

const maps = new WeakMap();

export function initMap(svg, page) {
  const home = svg.getAttribute('viewBox').split(' ').map(Number);
  let view = [...home];
  let drag = null;

  const apply = () => {
    svg.setAttribute('viewBox', view.join(' '));
    svg.style.setProperty('--zoom', view[2] / home[2]);
  };
  const toWorld = event => {
    const matrix = svg.getScreenCTM().inverse();
    return new DOMPoint(event.clientX, event.clientY).matrixTransform(matrix);
  };

  const onWheel = event => {
    event.preventDefault();
    const at = toWorld(event);
    const factor = Math.min(Math.max(view[2] * Math.exp(event.deltaY * 0.0012), home[2] / 60), home[2] * 1.2) / view[2];
    view = [at.x - (at.x - view[0]) * factor, at.y - (at.y - view[1]) * factor, view[2] * factor, view[3] * factor];
    apply();
  };
  const onDown = event => {
    if (event.button !== 0) {
      return;
    }
    const marker = event.target.closest('[data-marker].selected');
    drag = { marker, from: toWorld(event), moved: false, pointer: event.pointerId };
  };
  const onMove = event => {
    if (!drag) {
      return;
    }
    const at = toWorld(event);
    const dx = at.x - drag.from.x;
    const dy = at.y - drag.from.y;
    if (!drag.moved && Math.hypot(dx, dy) < view[2] / 250) {
      return;
    }
    if (!drag.moved) {
      drag.moved = true;
      svg.setPointerCapture(drag.pointer);
    }
    if (drag.marker) {
      drag.offset = [dx, dy];
      drag.marker.style.translate = `${dx}px ${dy}px`;
    } else {
      view = [view[0] - dx, view[1] - dy, view[2], view[3]];
      apply();
    }
  };
  const onUp = () => {
    if (drag?.moved && drag.marker && drag.offset) {
      drag.marker.style.translate = '';
      page.invokeMethodAsync('OnMarkerMoved', drag.marker.dataset.marker, drag.offset[0], drag.offset[1]);
    }
    if (drag?.moved) {
      // The click that ends a drag is not a selection.
      const swallow = event => event.stopPropagation();
      svg.addEventListener('click', swallow, { capture: true });
      setTimeout(() => svg.removeEventListener('click', swallow, { capture: true }), 0);
    }
    drag = null;
  };

  svg.addEventListener('wheel', onWheel, { passive: false });
  svg.addEventListener('pointerdown', onDown);
  svg.addEventListener('pointermove', onMove);
  svg.addEventListener('pointerup', onUp);
  svg.addEventListener('pointercancel', onUp);
  apply();
  maps.set(svg, () => {
    svg.removeEventListener('wheel', onWheel);
    svg.removeEventListener('pointerdown', onDown);
    svg.removeEventListener('pointermove', onMove);
    svg.removeEventListener('pointerup', onUp);
    svg.removeEventListener('pointercancel', onUp);
  });
}

export function disposeMap(svg) {
  if (svg) {
    maps.get(svg)?.();
    maps.delete(svg);
  }
}
