(function () {
  const datos = window.LITORAL;
  const medios = "medios/";

  const el = (tag, clase, texto) => {
    const nodo = document.createElement(tag);
    if (clase) nodo.className = clase;
    if (texto !== undefined) nodo.textContent = texto;
    return nodo;
  };
  const fechaLinda = (iso) => {
    if (!iso) return "";
    const [a, m, d] = iso.split("-").map(Number);
    const meses = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
    return `${d} de ${meses[m - 1]} de ${a}`;
  };

  // Avance general: tareas aprobadas sobre el total.
  const todas = datos.hitos.flatMap((h) => h.tareas);
  const hechas = todas.filter((t) => t.estado === "hecho").length;
  const porcentaje = Math.round((hechas / todas.length) * 100);
  const hitosCompletos = datos.hitos.filter((h) => h.tareas.every((t) => t.estado === "hecho")).length;
  document.getElementById("avance-texto").textContent =
    `${hechas} de ${todas.length} tareas terminadas · ${hitosCompletos} de ${datos.hitos.length} hitos completos · versión ${datos.version}`;
  requestAnimationFrame(() => {
    document.getElementById("barra").style.width = porcentaje + "%";
  });
  const numero = document.getElementById("porcentaje");
  const inicio = performance.now();
  (function contar(ahora) {
    const t = Math.min(1, (ahora - inicio) / 1200);
    numero.textContent = Math.round(porcentaje * (1 - Math.pow(1 - t, 3)));
    if (t < 1) requestAnimationFrame(contar);
  })(inicio);

  // Lo último y lo próximo
  // "ultimo" (id de hito) marca el último aprobado; si no está, el último hito de la lista con algo hecho.
  const conHecho = (h) => ({ h, t: [...h.tareas].reverse().find((t) => t.estado === "hecho") });
  const marcado = datos.ultimo ? datos.hitos.find((h) => h.id === datos.ultimo) : null;
  const ultima = (marcado && conHecho(marcado).t ? conHecho(marcado) : null)
    || [...datos.hitos].reverse().map(conHecho).find((x) => x.t);
  const ahora = document.getElementById("ahora");
  if (ultima) {
    const tarjeta = el("div", "tarjeta ultimo");
    tarjeta.append(el("div", "etiqueta", "Lo último"), el("h3", null, ultima.t.titulo));
    const p = el("p", null, ultima.t.texto || "");
    tarjeta.append(p);
    const ver = el("a", null, "Ver con video →");
    ver.href = "#" + ultima.h.id;
    tarjeta.append(ver);
    ahora.append(tarjeta);
  }
  const proximo = el("div", "tarjeta proximo");
  proximo.append(el("div", "etiqueta", "Lo que viene"), el("h3", null, datos.ahora.titulo), el("p", null, datos.ahora.texto));
  ahora.append(proximo);

  // Mapa de hitos y cada hito
  const mapa = document.getElementById("mapa");
  const contenedor = document.getElementById("hitos");
  for (const hito of datos.hitos) {
    const total = hito.tareas.length;
    const listas = hito.tareas.filter((t) => t.estado === "hecho").length;
    const clase = listas === total ? "completo" : listas > 0 ? "en-marcha" : "";

    const enlace = el("a");
    enlace.href = "#" + hito.id;
    enlace.title = hito.titulo;
    const tira = el("span");
    const relleno = el("i");
    relleno.style.width = (listas / total) * 100 + "%";
    tira.append(relleno);
    enlace.append(tira, document.createTextNode(hito.id));
    mapa.append(enlace);

    const seccion = el("section", "hito " + clase);
    seccion.id = hito.id;
    const cabeza = el("div", "hito-cabeza");
    cabeza.append(el("span", "hito-id", hito.id), el("h2", null, hito.titulo), el("span", "hito-cuenta", `${listas} de ${total} tareas`));
    seccion.append(cabeza, el("p", "hito-resumen", hito.resumen));

    const conContenido = hito.tareas.filter((t) => t.texto);
    const sueltas = hito.tareas.filter((t) => !t.texto);
    for (const tarea of conContenido) seccion.append(tarjetaDeTarea(tarea));
    if (sueltas.length) {
      const lista = el("ul", "pendientes");
      for (const tarea of sueltas) lista.append(el("li", tarea.estado === "hecho" ? "hecho" : "", tarea.titulo));
      seccion.append(lista);
    }
    if (hito.cierre) seccion.append(el("p", "hito-cierre", hito.cierre));
    contenedor.append(seccion);
  }

  function tarjetaDeTarea(tarea) {
    const caja = el("article", "tarea");
    const cabeza = el("div", "tarea-cabeza");
    cabeza.append(el("h3", null, tarea.titulo));
    cabeza.append(el("span", "sello " + tarea.estado, tarea.estado === "hecho" ? "✓ Terminado" : "En curso"));
    if (tarea.fecha) cabeza.append(el("span", "fecha", fechaLinda(tarea.fecha)));
    caja.append(cabeza, el("p", null, tarea.texto));

    if (tarea.videos && tarea.videos.length) {
      const videos = el("div", "videos");
      for (const v of tarea.videos) {
        const figura = el("figure", "video");
        const video = el("video");
        video.src = medios + v.src;
        video.poster = medios + v.src.replace(/\.mp4$/, ".jpg");
        video.controls = true;
        video.preload = "none";
        video.playsInline = true;
        figura.append(video, el("figcaption", null, v.pie));
        videos.append(figura);
      }
      caja.append(videos);
    }
    if (tarea.fotos && tarea.fotos.length) {
      const galeria = el("div", "galeria");
      for (const f of tarea.fotos) {
        const figura = el("figure");
        const img = el("img");
        img.src = medios + f.src;
        img.alt = f.pie;
        img.loading = "lazy";
        figura.append(img, el("figcaption", null, f.pie));
        figura.addEventListener("click", () => abrirVisor(medios + f.src, f.pie));
        galeria.append(figura);
      }
      caja.append(galeria);
    }
    return caja;
  }

  // Resaltar en el mapa el hito que se está viendo
  const enlaces = [...mapa.querySelectorAll("a")];
  const observador = new IntersectionObserver((entradas) => {
    for (const e of entradas) {
      if (e.isIntersecting) enlaces.forEach((a) => a.classList.toggle("activo", a.getAttribute("href") === "#" + e.target.id));
    }
  }, { rootMargin: "-40% 0px -55% 0px" });
  document.querySelectorAll(".hito").forEach((s) => observador.observe(s));

  // Visor de fotos
  const visor = document.getElementById("visor");
  function abrirVisor(src, pie) {
    document.getElementById("visor-img").src = src;
    document.getElementById("visor-pie").textContent = pie;
    visor.hidden = false;
  }
  const cerrar = () => (visor.hidden = true);
  visor.addEventListener("click", (e) => { if (e.target === visor || e.target.id === "visor-cerrar") cerrar(); });
  document.addEventListener("keydown", (e) => { if (e.key === "Escape") cerrar(); });

  document.getElementById("actualizado").textContent = "Actualizado el " + fechaLinda(datos.actualizado) + ".";
})();
