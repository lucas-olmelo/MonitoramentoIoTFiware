# Monitoramento Ambiental e Controle Inteligente IoT com FIWARE e ASP.NET Core MVC

Sistema completo de Internet das Coisas (IoT) para monitoramento em tempo real de temperatura, umidade e luminosidade, persistência histórica de dados e atuação automática de alertas sonoros e visuais, integrando um **ESP32 (Wokwi)**, a plataforma **FIWARE** hospedada na **AWS EC2 (Learner Lab)** e uma aplicação web em **ASP.NET Core MVC**.

---

## 1. Objetivo

Desenvolver uma solução fim a fim de telemetria e controle IoT capaz de:
1. Coletar dados ambientais (**temperatura**, **umidade** e **luminosidade**) por meio de um microcontrolador ESP32 e publicá-los via protocolo **MQTT (UltraLight 2.0)** no **FIWARE IoT Agent**.
2. Armazenar o estado atual no **Orion Context Broker** e manter o histórico temporal (*Short-Time Historic*) no **MongoDB** através do **STH-Comet**.
3. Disponibilizar uma aplicação web em **ASP.NET Core MVC** que consome exclusivamente as APIs REST do FIWARE (sem dependência de banco de dados local) para:
   * Realizar o **CRUD completo** de Dispositivos (IoT Agent), Entidades (Orion) e Subscriptions (STH-Comet).
   * Consultar mensagens históricas IoT com filtros dinâmicos via **AJAX**.
   * Exibir um **Dashboard** com valores atuais, médias móveis e gráficos históricos.
   * Analisar continuamente as médias móveis das três grandezas dentro de uma janela configurável e disparar automaticamente comandos de **alerta** (ou retorno à **normalidade**) ao ESP32, respeitando uma ordem de prioridade.

---

## 2. Diagrama da Arquitetura Completa

```mermaid
flowchart LR
    subgraph WOKWI["Simulação Hardware (Wokwi - ESP32 DevKit V1)"]
        direction TB
        DHT["Sensor DHT11\n(D15 - Temp/Umid)"]
        LDR["Sensor LDR\n(D34 - Luminosidade)"]
        RGB["LED RGB\n(D12/D14/D27 - Cor e Alerta Azul)"]
        BUZ["Buzzer\n(D25 - Tons de Alerta)"]
        LED["LED Onboard\n(D2 - Lâmpada)"]
        ESP["ESP32\n(PubSubClient MQTT)"]

        DHT --> ESP
        LDR --> ESP
        ESP --> RGB
        ESP --> BUZ
        ESP --> LED
    end

    subgraph AWS["AWS EC2 Ubuntu (Learner Lab - Docker Compose)"]
        direction TB
        MOSQ["Eclipse Mosquitto\nMQTT Broker (:1883)"]
        IOTA["FIWARE IoT Agent\nUltraLight 2.0 (:4041)"]
        ORION["Orion Context Broker\nNGSI-v2 (:1026)"]
        STH["STH-Comet\nShort-Time Historic (:8666)"]
        MONGO[("MongoDB\n(Orion + Histórico STH)")]

        MOSQ <-->|"MQTT /TEF/.../attrs & /cmd"| IOTA
        IOTA <-->|"NGSI-v2"| ORION
        ORION -->|"Subscriptions (httpCustom)"| STH
        ORION <--> MONGO
        STH <--> MONGO
    end

    subgraph APP["Aplicação Web (ASP.NET Core MVC)"]
        direction TB
        CRUD["CRUDs FIWARE\n(Dispositivos, Entidades, Subscriptions)"]
        AJAX["Consulta IoT\n(Filtros AJAX + Partial View)"]
        DASH["Dashboard & Motor de Controle\n(Gráficos Chart.js + Média Móvel + Alertas)"]
    end

    ESP <-->|"TCP/MQTT :1883"| MOSQ
    CRUD <-->|"REST :4041 / :1026"| IOTA
    CRUD <-->|"REST :1026"| ORION
    AJAX -->|"REST GET :8666"| STH
    DASH -->|"REST GET :8666 (lastN)"| STH
    DASH -->|"REST PATCH :1026 (alert/cmd)"| ORION
```

### Fluxo de Comunicação (UltraLight 2.0)

| Dispositivo (`device_id`) | Entidade no Orion (`entity_name`) | Tipo (`entity_type`) | Tópicos MQTT | Atributos (`object_id`) | Comandos |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `lamp001` | `urn:ngsi-ld:Lamp:001` | `Lamp` | `/TEF/lamp001/attrs`, `/cmd`, `/cmdexe` | `l` (`luminosity`), `s` (`state`) | `on`, `off` |
| `dht001` | `urn:ngsi-ld:Dht:001` | `Dht` | `/TEF/dht001/attrs` | `t` (`temperature`), `h` (`humidity`) | — |
| `rgb001` | `urn:ngsi-ld:RgbLed:001` | `RgbLed` | `/TEF/rgb001/attrs`, `/cmd`, `/cmdexe` | `c` (`currentColor`) | `color`, `off` |
| `alert001` | `urn:ngsi-ld:Alert:001` | `Alert` | `/TEF/alert001/attrs`, `/cmd`, `/cmdexe` | `a` (`activeAlert`) | `alert` |

---

## 3. Componentes e Pinagem (ESP32 DevKit V1)

| Componente | Função no Projeto | Pino do Componente | Pino no ESP32 | Observações |
| :--- | :--- | :--- | :--- | :--- |
| **ESP32 DevKit V1** | Microcontrolador Wi-Fi / MQTT | — | — | Alimentação virtual no Wokwi |
| **Sensor DHT11** | Leitura de Temperatura e Umidade | `VCC` / `DATA` / `GND` | `3V3` / **`D15`** / `GND` | Publica a cada $5\text{ s}$ (`t\|...\|h\|...`) |
| **Módulo LDR** | Leitura de Luminosidade ($0\%$ a $100\%$) | `VCC` / `AO` / `GND` | `3V3` / **`D34`** / `GND` | Entrada ADC ($0\text{–}4095$ mapeado para $0\text{–}100\%$) |
| **LED Onboard** | Atuador da lâmpada (`lamp001`) | Interno | **`D2`** | Acionado via comandos `on` / `off` |
| **LED RGB (Cátodo Comum)** | Cor manual (`rgb001`) e Alerta Azul (`alert001`) | `R` / `G` / `B` / `COM` | **`D12`** / **`D14`** / **`D27`** / `GND` | Usar resistores de $220\,\Omega$ em série nos pinos R, G e B |
| **Buzzer Piezo** | Alerta sonoro com frequências distintas | `+` (Positivo) / `-` (Negativo) | **`D25`** / `GND` | Controlado por `tone()` / `noTone()` |

---

## 4. Limites de Normalidade e Tabela de Alertas

A aplicação ASP.NET Core consulta o histórico das últimas leituras no **STH-Comet**, calcula a **média móvel** em uma janela configurável (padrão: $N = 5$ últimas leituras) e compara os resultados com os limites abaixo (ajustáveis em tempo real no Dashboard):

### Limites Padrão de Normalidade

| Grandeza | Faixa Normal (Padrão) | Unidade / Escala |
| :--- | :--- | :--- |
| **Temperatura** | $18.0\,^\circ\text{C}$ a $30.0\,^\circ\text{C}$ | Graus Celsius ($^\circ\text{C}$) |
| **Umidade** | $30.0\%$ a $75.0\%$ | Umidade Relativa ($\%$) |
| **Luminosidade** | $15\%$ a $85\%$ | Escala linear ADC ($0\text{–}100\%$) |

### Regra de Prioridade em Anomalias Simultâneas

Quando mais de uma grandeza estiver fora dos limites ao mesmo tempo, prevalece a seguinte hierarquia de criticidade:

$$1^\circ\text{ Temperatura (\texttt{TEMP})} \;\;>\;\; 2^\circ\text{ Umidade (\texttt{HUM})} \;\;>\;\; 3^\circ\text{ Luminosidade (\texttt{LUM})}$$

### Tabela de Alertas (Condição $\rightarrow$ LED $\rightarrow$ Buzzer)

| Prioridade | Código do Comando (`alert001@alert\|...`) | Condição (Média Móvel) | Comportamento do LED RGB | Tom do Buzzer |
| :---: | :--- | :--- | :--- | :--- |
| **1º** | `TEMP` | Média de Temperatura $< 18.0\,^\circ\text{C}$ ou $> 30.0\,^\circ\text{C}$ | Pisca em **Azul** (`0, 0, 255`) a cada $300\text{ ms}$ | **$2000\text{ Hz}$** (Tom agudo pulsante) |
| **2º** | `HUM` | Média de Umidade $< 30.0\%$ ou $> 75.0\%$ | Pisca em **Azul** (`0, 0, 255`) a cada $300\text{ ms}$ | **$1000\text{ Hz}$** (Tom médio pulsante) |
| **3º** | `LUM` | Média de Luminosidade $< 15\%$ ou $> 85\%$ | Pisca em **Azul** (`0, 0, 255`) a cada $300\text{ ms}$ | **$500\text{ Hz}$** (Tom grave pulsante) |
| **—** | `NORMAL` | Todas as três médias dentro dos limites | **Desligado** (`0, 0, 0`) *(libera controle manual RGB)* | **Desligado** (`noTone`) |

> **Observação:** Enquanto houver um alerta ativo (`TEMP`, `HUM` ou `LUM`), comandos manuais de cor enviados ao dispositivo `rgb001` são bloqueados pelo ESP32 para garantir a integridade da sinalização de emergência.

---

## 5. Deploy no AWS Learner Lab (Passo a Passo)

### Passo 1: Iniciar o Laboratório e Criar a Instância EC2
1. Acesse o **AWS Academy Learner Lab**, clique em **Start Lab** e aguarde o indicador ficar verde.
2. Clique em **AWS** para abrir o console e acesse o serviço **EC2** $\rightarrow$ **Launch Instance**.
3. Configure a instância:
   * **Name:** `fiware-iot-server`
   * **AMI (Sistema Operacional):** `Ubuntu Server 22.04 LTS` ou `24.04 LTS` (64-bit x86).
   * **Instance type:** `t2.micro` ou `t3.small` (recomendado `t3.small` para rodar todos os containers FIWARE com folga).
   * **Key pair:** Selecione `vockey` (ou crie uma nova chave `.pem`).
4. Em **Network settings (Security Group)**, crie as regras de entrada (**Inbound rules**) liberando as portas do FIWARE:

| Tipo | Protocolo | Porta | Origem (Source) | Serviço |
| :--- | :--- | :---: | :--- | :--- |
| SSH | TCP | `22` | `0.0.0.0/0` | Acesso remoto ao Ubuntu |
| Custom TCP | TCP | `1883` | `0.0.0.0/0` | Mosquitto MQTT Broker |
| Custom TCP | TCP | `1026` | `0.0.0.0/0` | Orion Context Broker |
| Custom TCP | TCP | `4041` | `0.0.0.0/0` | IoT Agent MQTT |
| Custom TCP | TCP | `8666` | `0.0.0.0/0` | STH-Comet (Histórico) |

5. Clique em **Launch Instance** e anote o **Public IPv4 address** gerado pela AWS.

### Passo 2: Instalar Docker e Subir a Stack FIWARE na EC2
1. Conecte-se à instância via **EC2 Instance Connect** (pelo navegador) ou via SSH:
   ```bash
   ssh -i "labsuser.pem" ubuntu@<IP_PUBLICO_EC2>
   ```
2. Atualize o sistema e instale o Docker e o Docker Compose:
   ```bash
   sudo apt update && sudo apt upgrade -y
   sudo apt install -y docker.io docker-compose git
   sudo usermod -aG docker $USER
   newgrp docker
   ```
3. Clone o repositório base do FIWARE e suba os containers:
   ```bash
   git clone https://github.com/fabiocabrini/fiware.git
   cd fiware
   docker-compose up -d
   ```
4. Verifique se todos os containers (`fiware-orion`, `fiware-iot-agent`, `fiware-sth-comet`, `fiware-mosquitto`, `db-mongo`) estão rodando com status `Up`:
   ```bash
   docker ps
   ```
5. Valide a API do Orion:
   ```bash
   curl http://localhost:1026/version
   ```

> **Atenção (AWS Learner Lab):** Sempre que a sessão do laboratório expirar ou a instância EC2 for parada e iniciada novamente, a AWS atribuirá um **novo IPv4 Público**. Atualize esse novo IP no código do Wokwi (`MQTT_BROKER`) e na tela inicial da aplicação ASP.NET Core.

---

## 6. Como Executar o Projeto

### 6.1. Provisionamento no FIWARE (via Aplicação Web ou Postman)
Antes de iniciar a coleta histórica, certifique-se de que:
1. O **Service Group** (`apikey: TEF`, `fiware-service: smart`, `fiware-servicepath: /`) esteja criado na porta `4041/iot/services`.
2. Os 4 dispositivos (`lamp001`, `dht001`, `rgb001` e `alert001`) estejam provisionados — você pode cadastrá-los diretamente pelo menu **Dispositivos (IoT Agent)** da aplicação ASP.NET Core (usando os botões de preenchimento rápido) ou via Postman (`POST :4041/iot/devices`).
3. As **Subscriptions** para `urn:ngsi-ld:Lamp:001` (`luminosity`) e `urn:ngsi-ld:Dht:001` (`temperature`, `humidity`) estejam criadas no menu **Subscriptions (STH-Comet)** apontando para `http://sth-comet:8666/notify`.

### 6.2. Simulação no Wokwi (ESP32)
1. Abra o projeto no **Wokwi** com o circuito montado conforme a seção **Componentes e Pinagem**.
2. Confirme que o arquivo `libraries.txt` contém:
   ```text
   PubSubClient
   DHT sensor library
   ```
3. No arquivo `sketch.ino`, atualize a constante `MQTT_BROKER` com o **IPv4 Público** da sua EC2:
   ```cpp
   const char* MQTT_BROKER = "SEU_IP_PUBLICO_EC2";
   ```
4. Clique em **Start Simulation** e confirme no *Serial Monitor* a mensagem `connected` e os envios periódicos para `/TEF/lamp001/attrs/l` e `/TEF/dht001/attrs`.

### 6.3. Aplicação Web ASP.NET Core MVC (`MonitoramentoIoTFiware`)
1. Descompacte o projeto e abra `MonitoramentoIoTFiware.csproj` no **Visual Studio 2022** (ou execute via CLI com `dotnet run`).
2. Opcionalmente, edite o arquivo `appsettings.json` com o IP inicial da sua EC2 (e marque `"UsarProxyFesa": true` apenas se estiver executando atrás de proxy corporativo):
   ```json
   "Fiware": {
     "IpServidor": "SEU_IP_PUBLICO_EC2",
     "PortaOrion": 1026,
     "PortaIotAgent": 4041,
     "PortaSthComet": 8666,
     "FiwareService": "smart",
     "FiwareServicePath": "/",
     "ApiKey": "TEF",
     "UsarProxyFesa": false
   }
   ```
3. Pressione **`F5`** no Visual Studio (ou rode `dotnet run` no terminal dentro da pasta do projeto).
4. Na tela inicial (**Home**), você pode alterar o **IP da EC2** dinamicamente a qualquer momento sem reiniciar a aplicação.
5. Utilize o menu superior para acessar:
   * **Dispositivos (IoT Agent):** CRUD de dispositivos no IoT Agent (`4041`).
   * **Entidades (Orion):** CRUD de entidades e atributos no Orion (`1026`).
   * **Subscriptions (STH-Comet):** CRUD de assinaturas históricas no Orion (`1026`).
   * **Consulta IoT (AJAX):** Consulta histórica com filtros dinâmicos no STH-Comet (`8666`) sem recarregar a página.
   * **Dashboard & Gráficos:** Visualização em tempo real (atualização a cada $5\text{ s}$), gráficos históricos (Chart.js), controle manual e motor automático de alertas.

---

## 7. Integrantes

| Nome Completo | RA |
| :--- | :--- |
| *Anderson Hilário* | *082240033* |
| *Arthur Menezes* | *082240015* |
| *Gabriel Ramos* | *082240005* |
| *Gustavo Kenji* | *082240019* |
| *Lucas O. de Melo* | *082240014* |
