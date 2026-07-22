
*  Build the image: `docker build -t citadel.agent.v1 .`
	* Run the image:  `docker run -d -p 9000:9000 -e HUB_PUBLIC_KEY="XXMnqVdd2fshbmdg8F4CNu41PD+AIJJnakDBRwllyeg=" -v "/var/run/docker.sock:/var/run/docker.sock" --name citadel.agent.v1 citadel.agent.v1`

* Docker debug profiles use separate local env files:
	* `.env.agent` is for the regular inbound agent. It uses port `9000`.
	* `.env.build-agent` is for a self-managed build pool agent. It runs the inbound gRPC server on container port `9000`, published locally as `9001`.
	* `.env.edge-build-agent` is for a self-managed build pool agent that connects outbound through Edge Agent mode.
	* `.env.edge` is for Edge Agent mode. It has no published port because the agent connects outbound to Citadel Core.
	* `.env.agent.example`, `.env.build-agent.example`, `.env.edge-build-agent.example`, and `.env.edge.example` are safe templates. Keep real `.env.agent`, `.env.build-agent`, `.env.edge-build-agent`, and `.env.edge` local.

* Edge Agent mode uses `.env.edge` for outbound-only connections:
	* `CITADEL_AGENT_MODE=edge` enables Edge Agent mode.
	* `CITADEL_EDGE_AGENT_PROFILE=edge-agent` identifies the regular Edge Agent profile in logs.
	* `CITADEL_CORE_URL` points to the Citadel Core Edge Agent gRPC endpoint. For local Docker testing, use `http://host.docker.internal:8001`.
	* `CITADEL_EDGE_ENROLLMENT_TOKEN` is copied from the Citadel platform enrollment screen for first enrollment.
	* `CITADEL_EDGE_AGENT_KEY_PATH` and `CITADEL_EDGE_IDENTITY_PATH` persist the agent key and enrolled identity.
	* Run with `docker run -d --env-file .env.edge --name citadel-agent --restart=always -v "/var/run/docker.sock:/var/run/docker.sock" -v "citadel_edge_agent_data:/app/data" citadel.agent.v1`.

* Regular inbound agent mode uses `.env.agent`:
	* `HUB_PUBLIC_KEY` is the Citadel Core hub public key.
	* Run with `docker run -d --env-file .env.agent -p 9000:9000 --name citadel-agent --restart=always -v "/var/run/docker.sock:/var/run/docker.sock" citadel.agent.v1`.

* Self-managed build pool agent mode uses `.env.build-agent`:
	* It is the same inbound gRPC agent runtime, but with a separate container name and host port so it can run alongside the regular inbound agent.
	* `HUB_PUBLIC_KEY` is the Citadel Core hub public key.
	* Run with `docker run -d --env-file .env.build-agent -p 9001:9000 --name citadel-agent-build --restart=always -v "/var/run/docker.sock:/var/run/docker.sock" citadel.agent.v1`.
	* In Citadel, configure the build pool endpoint as `http://host.docker.internal:9001` when Core is running in Docker on the same host, or `http://<builder-host>:9001` from another host.

* Edge self-managed build pool agent mode uses `.env.edge-build-agent`:
	* It is the same Edge Agent runtime, but dedicated to builds and using its own persisted identity volume.
	* `CITADEL_EDGE_AGENT_PROFILE=edge-build-agent` identifies the build Edge Agent profile in logs.
	* Create a dedicated Edge Agent platform in Citadel, copy its enrollment token, then select that platform in the Build Pool connection settings.
	* Run with `docker run -d --env-file .env.edge-build-agent --name citadel-agent-build-edge --restart=always -v "/var/run/docker.sock:/var/run/docker.sock" -v "citadel_edge_build_agent_data:/app/data" citadel.agent.v1`.

* Docker 28+ blocks LAN by default, but we can work around it using --publish with a host IP or Docker Desktop settings
	* Option 1: docker run -p <lan-ip>:9000:9000 citadel-agent:dev  
	* Option 2: Use a reverse proxy / NAT
		* Run Nginx or HAProxy on Citadel server.
		* Forward LAN requests (<lan-ip>:9000) to the Citadel Agent (localhost:9000)
    * Option 3: Use a VPN or overlay network. If the machines are not always on the same subnet:
		* Use WireGuard / Tailscale / ZeroTier to create a virtual LAN.
		* Then Citadel server can connect to the Agent using the virtual IP.

if for some reason you need to run the agent on the same machine as the server, you can use the http://host.docker.internal:9000 address
