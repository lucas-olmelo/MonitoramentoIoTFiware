// =========================================================================
// 1. Consulta Avancada de Mensagens IoT via AJAX
// =========================================================================
function aplicaFiltroConsultaIoT() {
    var vSensor = document.getElementById('sensor').value;
    var vLastN = document.getElementById('lastN').value;
    var vValorMin = document.getElementById('valorMin').value;
    var vValorMax = document.getElementById('valorMax').value;

    $.ajax({
        url: "/ConsultaIoT/ObtemDadosConsultaAvancada",
        data: {
            sensor: vSensor,
            lastN: vLastN,
            valorMin: vValorMin,
            valorMax: vValorMax
        },
        beforeSend: function () {
            document.getElementById('resultadoConsulta').innerHTML =
                "<div class='alert alert-info'>Consultando API do STH-Comet no FIWARE...</div>";
        },
        success: function (dados) {
            if (dados.erro != undefined && dados.erro === true) {
                alert("Erro na consulta: " + dados.msg);
                document.getElementById('resultadoConsulta').innerHTML =
                    "<div class='alert alert-danger'>" + dados.msg + "</div>";
            } else {
                document.getElementById('resultadoConsulta').innerHTML = dados;
            }
        },
        error: function () {
            document.getElementById('resultadoConsulta').innerHTML =
                "<div class='alert alert-danger'>Falha de comunicação com o servidor ASP.NET.</div>";
        }
    });
}

// =========================================================================
// 2. Dashboard em Tempo Real com Chart.js + Controle de Alertas via AJAX
// =========================================================================
var chartDht = null;
var chartLum = null;

function atualizarDashboard() {
    if (!document.getElementById('graficoDht')) return;

    var params = {
        janelaMedia: $("#janelaMedia").val(),
        lastN: 25,
        tempMin: $("#tempMin").val(),
        tempMax: $("#tempMax").val(),
        humMin: $("#humMin").val(),
        humMax: $("#humMax").val(),
        lumMin: $("#lumMin").val(),
        lumMax: $("#lumMax").val(),
        controleAutomatico: $("#chkControleAuto").is(":checked")
    };

    $.ajax({
        url: "/Dashboard/ObterDadosDashboard",
        data: params,
        dataType: "json",
        success: function (dados) {
            if (dados.erro) {
                $("#bannerStatus")
                    .removeClass("alert-success alert-secondary")
                    .addClass("alert-danger")
                    .html("<strong>Erro ao consultar FIWARE:</strong> " + dados.msg);
                return;
            }

            // Atualiza Banner de Status / Alerta
            var banner = $("#bannerStatus");
            banner.removeClass("alert-secondary alert-success alert-danger alert-warning");
            var textoExtra = dados.avisoComando ? " <br/><small>" + dados.avisoComando + "</small>" : "";

            if (dados.estado === "NORMAL") {
                banner.addClass("alert-success").html("<strong>STATUS: NORMALIDADE</strong> — " + dados.motivo + textoExtra);
            } else {
                banner.addClass("alert-danger").html("<strong>ALERTA ATIVO: " + dados.estado + "</strong> — " + dados.motivo + textoExtra);
            }

            // Atualiza Cards
            $("#cardTempAtual").text(dados.tempAtual != null ? dados.tempAtual.toFixed(1) + " °C" : "-- °C");
            $("#cardTempMedia").text(dados.mediaTemp != null ? dados.mediaTemp.toFixed(1) + " °C" : "-- °C");

            $("#cardHumAtual").text(dados.humAtual != null ? dados.humAtual.toFixed(1) + " %" : "-- %");
            $("#cardHumMedia").text(dados.mediaHum != null ? dados.mediaHum.toFixed(1) + " %" : "-- %");

            $("#cardLumAtual").text(dados.lumAtual != null ? dados.lumAtual.toFixed(0) + " %" : "-- %");
            $("#cardLumMedia").text(dados.mediaLum != null ? dados.mediaLum.toFixed(1) + " %" : "-- %");

            // Renderiza Grafico 1 (Temperatura e Umidade)
            var labelsDht = dados.historicoTemp.map(function (x) { return x.hora; });
            var valoresTemp = dados.historicoTemp.map(function (x) { return x.valor; });
            var valoresHum = dados.historicoHum.map(function (x) { return x.valor; });

            renderizarGraficoDht(labelsDht, valoresTemp, valoresHum);

            // Renderiza Grafico 2 (Luminosidade)
            var labelsLum = dados.historicoLum.map(function (x) { return x.hora; });
            var valoresLum = dados.historicoLum.map(function (x) { return x.valor; });

            renderizarGraficoLum(labelsLum, valoresLum);
        }
    });
}

function renderizarGraficoDht(labels, temps, hums) {
    var ctx = document.getElementById('graficoDht').getContext('2d');
    if (chartDht != null) {
        chartDht.data.labels = labels;
        chartDht.data.datasets[0].data = temps;
        chartDht.data.datasets[1].data = hums;
        chartDht.update();
        return;
    }

    chartDht = new Chart(ctx, {
        type: 'line',
        data: {
            labels: labels,
            datasets: [
                {
                    label: 'Temperatura (°C)',
                    data: temps,
                    borderColor: '#dc3545',
                    backgroundColor: 'rgba(220, 53, 69, 0.1)',
                    tension: 0.25,
                    fill: true
                },
                {
                    label: 'Umidade (%)',
                    data: hums,
                    borderColor: '#007bff',
                    backgroundColor: 'rgba(0, 123, 255, 0.1)',
                    tension: 0.25,
                    fill: true
                }
            ]
        },
        options: {
            responsive: true,
            animation: false
        }
    });
}

function renderizarGraficoLum(labels, lums) {
    var ctx = document.getElementById('graficoLum').getContext('2d');
    if (chartLum != null) {
        chartLum.data.labels = labels;
        chartLum.data.datasets[0].data = lums;
        chartLum.update();
        return;
    }

    chartLum = new Chart(ctx, {
        type: 'line',
        data: {
            labels: labels,
            datasets: [
                {
                    label: 'Luminosidade (%)',
                    data: lums,
                    borderColor: '#fd7e14',
                    backgroundColor: 'rgba(253, 126, 20, 0.2)',
                    tension: 0.25,
                    fill: true
                }
            ]
        },
        options: {
            responsive: true,
            animation: false,
            scales: {
                y: {
                    beginAtZero: true,
                    max: 100
                }
            }
        }
    });
}

// =========================================================================
// 3. Envio de Comandos Manuais via AJAX para o Orion
// =========================================================================
function enviarComandoManual(entityId, comando, valor) {
    $.ajax({
        type: "POST",
        url: "/Entidade/EnviarComandoAjax",
        data: { entityId: entityId, comando: comando, valor: valor },
        success: function (res) {
            var el = $("#msgComandoManual");
            if (res.erro) {
                el.removeClass("text-success").addClass("text-danger").text("Erro: " + res.msg);
            } else {
                el.removeClass("text-danger").addClass("text-success").text(res.msg);
            }
        }
    });
}

function enviarCorRgb() {
    var hex = $("#corRgbPicker").val().replace('#', '');
    var r = parseInt(hex.substring(0, 2), 16);
    var g = parseInt(hex.substring(2, 4), 16);
    var b = parseInt(hex.substring(4, 6), 16);
    enviarComandoManual('urn:ngsi-ld:RgbLed:001', 'color', r + ',' + g + ',' + b);
}

// =========================================================================
// 4. Presets para facilitar o cadastro de Dispositivos e Subscriptions
// =========================================================================
function preencherPresetDispositivo(tipo) {
    if (tipo === 'lamp') {
        $("#Id").val("lamp001");
        $("#EntityName").val("urn:ngsi-ld:Lamp:001");
        $("#EntityType").val("Lamp");
        $("#AtributosTexto").val("s:state:Text; l:luminosity:Integer");
        $("#ComandosTexto").val("on, off");
    } else if (tipo === 'dht') {
        $("#Id").val("dht001");
        $("#EntityName").val("urn:ngsi-ld:Dht:001");
        $("#EntityType").val("Dht");
        $("#AtributosTexto").val("t:temperature:Float; h:humidity:Float");
        $("#ComandosTexto").val("");
    } else if (tipo === 'rgb') {
        $("#Id").val("rgb001");
        $("#EntityName").val("urn:ngsi-ld:RgbLed:001");
        $("#EntityType").val("RgbLed");
        $("#AtributosTexto").val("c:currentColor:Text");
        $("#ComandosTexto").val("color, off");
    } else if (tipo === 'alert') {
        $("#Id").val("alert001");
        $("#EntityName").val("urn:ngsi-ld:Alert:001");
        $("#EntityType").val("Alert");
        $("#AtributosTexto").val("a:activeAlert:Text");
        $("#ComandosTexto").val("alert");
    }
}

function preencherPresetSubscription(tipo) {
    if (tipo === 'dht') {
        $("#Description").val("Notifica STH-Comet sobre mudancas no DHT11");
        $("#EntityId").val("urn:ngsi-ld:Dht:001");
        $("#EntityType").val("Dht");
        $("#Attributes").val("temperature, humidity");
        $("#AttributeType").val("Float");
    } else if (tipo === 'lamp') {
        $("#Description").val("Notifica STH-Comet sobre mudancas na luminosidade");
        $("#EntityId").val("urn:ngsi-ld:Lamp:001");
        $("#EntityType").val("Lamp");
        $("#Attributes").val("luminosity");
        $("#AttributeType").val("Integer");
    }
}
