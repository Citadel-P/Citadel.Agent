
*  Build the image: `docker build -t citadel.agent.v1 .`
	* Run the image:  `docker run -d -p 9000:9000 -e HUB_PUBLIC_KEY="XXMnqVdd2fshbmdg8F4CNu41PD+AIJJnakDBRwllyeg=" -v "/var/run/docker.sock:/var/run/docker.sock" --name citadel.agent.v1 citadel.agent.v1`

* Docker 28+ blocks LAN by default, but we can work around it using --publish with a host IP or Docker Desktop settings
	* Option 1: docker run -p <lan-ip>:9000:9000 citadel-agent:dev  
	* Option 2: Use a reverse proxy / NAT
		* Run Nginx or HAProxy on Citadel server.
		* Forward LAN requests (<lan-ip>:9000) to the Citadel Agent (localhost:9000)
    * Option 3: Use a VPN or overlay network. If the machines are not always on the same subnet:
		* Use WireGuard / Tailscale / ZeroTier to create a virtual LAN.
		* Then Citadel server can connect to the Agent using the virtual IP.

if for some reason you need to run the agent on the same machine as the server, you can use the http://host.docker.internal:9000 address