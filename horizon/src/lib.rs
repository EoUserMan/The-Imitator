use mod_api::{
    BlockEntityDrawContext, ClientHost, ClientTickPostEvent, Command, CommandSource,
    CubeFace, EntityRenderState, EntityRenderer, Flow, Hooks, RegisterCommandsEvent,
    RegisterEntityRenderersEvent, Registrar, RegistrationContext, RunModCommandEvent,
    ServerHost, ServerTickEvent, ServerTickPhase, Text,
};
use std::collections::HashMap;
use std::sync::{Arc, Mutex};

const WATCHER: &str = "the_imitator:watcher";
const IMITATOR: &str = "the_imitator:imitator";

#[derive(Clone)]
struct LocalDisguiseSkin {
    texture: String,
    slim: bool,
    show_hat: bool,
}

// Filled from Horizon's client skin list; the entity renderer itself has no ClientHost.
static LOCAL_DISGUISE_SKIN: Mutex<Option<LocalDisguiseSkin>> = Mutex::new(None);

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Phase { Waiting, Watching, Stalking, Chasing }

impl Phase {
    fn label(self) -> &'static str {
        match self {
            Self::Waiting => "aguardando primeira aparição",
            Self::Watching => "observando",
            Self::Stalking => "perseguindo à distância",
            Self::Chasing => "perseguição",
        }
    }
}

struct Encounter {
    phase: Phase,
    ticks: u32,
    paused: bool,
    watch_ticks: u32,
    stalk_ticks: u32,
}

impl Encounter {
    fn new(uuid: u128) -> Self {
        Self {
            phase: Phase::Waiting,
            ticks: 0,
            paused: false,
            watch_ticks: 600 + (uuid % 301) as u32,
            stalk_ticks: 1_900 + ((uuid >> 8) % 601) as u32,
        }
    }
}

#[derive(Default)]
pub struct TheImitator {
    encounters: Mutex<HashMap<u128, Encounter>>,
}

enum TickAction {
    SpawnWatcher(String, String, u128),
    RepositionWatcher(String, String),
    Reveal(String, String),
    Cleanup(String),
}

fn valid_player_name(name: &str) -> bool {
    (3..=16).contains(&name.len())
        && name.bytes().all(|b| b.is_ascii_alphanumeric() || b == b'_')
}

fn tag_for(uuid: u128) -> String { format!("ti_{uuid:032x}") }

fn run(host: &mut dyn ServerHost, line: &str) {
    let _ = host.commands().run_command(line);
}

fn feedback(host: &mut dyn ServerHost, message: impl Into<String>) {
    let _ = host.commands().feedback(Text::literal(message.into()));
}

fn spawn_watcher(host: &mut dyn ServerHost, player: &str, tag: &str, uuid: u128) {
    run(host, "time set midnight");
    run(host, "weather clear 1000000");
    let x = (uuid % 19) as i32 - 9;
    let z = ((uuid >> 8) % 19) as i32 - 9;
    let flash = format!("execute at {player} run particle minecraft:flash ~{x} ~3 ~{z} 0 0 0 0 1 force");
    let thunder = format!("execute at {player} run playsound minecraft:entity.lightning_bolt.thunder ambient @a ~{x} ~3 ~{z} 0.55 0.85");
    run(host, &flash);
    run(host, &thunder);
    let summon = format!("execute at {player} run summon {WATCHER} ^ ^ ^-7 {{NoAI:1b,Silent:1b,PersistenceRequired:1b,CustomName:'{{\"text\":\"Steve\"}}',Tags:[\"{tag}\",\"the_imitator_watcher\"]}}");
    run(host, &summon);
}

fn reposition_watcher(host: &mut dyn ServerHost, player: &str, tag: &str) {
    let line = format!("execute at {player} run tp @e[type={WATCHER},tag={tag},limit=1] ^4 ^ ^-9");
    run(host, &line);
}

fn reveal_imitator(host: &mut dyn ServerHost, player: &str, tag: &str) {
    run(host, &format!("kill @e[tag={tag},type={WATCHER}]"));
    let summon = format!("execute at {player} run summon {IMITATOR} ^ ^ ^-5 {{NoAI:0b,Silent:0b,PersistenceRequired:1b,CustomName:'{{\"text\":\"???\",\"color\":\"dark_red\",\"italic\":true}}',CustomNameVisible:1b,Tags:[\"{tag}\",\"the_imitator_hunter\"]}}");
    run(host, &summon);
}

fn cleanup(host: &mut dyn ServerHost, tag: &str) {
    run(host, &format!("kill @e[tag={tag}]"));
}

impl TheImitator {
    fn command(&self, host: &mut dyn ServerHost, event: &mut RunModCommandEvent<'_>) -> Flow {
        let player = match &event.source {
            CommandSource::Player { player, .. } => *player,
            _ => return Flow::Continue,
        };
        let Some(name) = player.name(&*host) else { return Flow::Continue; };
        if !valid_player_name(&name) { return Flow::Continue; }
        let uuid = player.uuid();
        let tag = tag_for(uuid);
        let action = event.command.literals.get(1).map(String::as_str).unwrap_or("status");
        match action {
            "spawn" => {
                {
                    let mut states = self.encounters.lock().unwrap();
                    let state = states.entry(uuid).or_insert_with(|| Encounter::new(uuid));
                    state.phase = Phase::Watching; state.ticks = 0; state.paused = false;
                }
                cleanup(host, &tag); spawn_watcher(host, &name, &tag, uuid);
                feedback(host, "The Imitator: o observador apareceu.");
            }
            "pursue" => {
                {
                    let mut states = self.encounters.lock().unwrap();
                    let state = states.entry(uuid).or_insert_with(|| Encounter::new(uuid));
                    state.phase = Phase::Chasing; state.ticks = 0; state.paused = false;
                }
                reveal_imitator(host, &name, &tag);
                feedback(host, "The Imitator: perseguição iniciada.");
            }
            "status" => {
                let label = self.encounters.lock().unwrap().get(&uuid)
                    .map(|s| if s.paused { "pausado" } else { s.phase.label() })
                    .unwrap_or("aguardando primeira aparição");
                feedback(host, format!("The Imitator: {label}."));
            }
            "clear" => {
                cleanup(host, &tag);
                let mut states = self.encounters.lock().unwrap();
                let state = states.entry(uuid).or_insert_with(|| Encounter::new(uuid));
                state.phase = Phase::Waiting; state.ticks = 0; state.paused = false;
                feedback(host, "The Imitator: encontro removido.");
            }
            "pause" => {
                let mut states = self.encounters.lock().unwrap();
                states.entry(uuid).or_insert_with(|| Encounter::new(uuid)).paused = true;
                feedback(host, "The Imitator: aparições pausadas.");
            }
            "resume" => {
                let mut states = self.encounters.lock().unwrap();
                states.entry(uuid).or_insert_with(|| Encounter::new(uuid)).paused = false;
                feedback(host, "The Imitator: aparições retomadas.");
            }
            "reset" => {
                cleanup(host, &tag);
                self.encounters.lock().unwrap().insert(uuid, Encounter::new(uuid));
                feedback(host, "The Imitator: ciclo reiniciado.");
            }
            _ => feedback(host, "Use /imitator spawn, status, pursue, clear, pause, resume ou reset."),
        }
        Flow::Cancel
    }
}

#[mod_api::horizon_mod]
impl Hooks for TheImitator {
    fn register(&self, _registrar: &mut dyn Registrar, _context: &RegistrationContext) {}

    fn register_commands(&self, _host: &mut dyn ServerHost, event: &mut RegisterCommandsEvent<'_>) {
        event.commands.extend([
            Command::op("imitator spawn", 2), Command::op("imitator status", 2),
            Command::op("imitator pursue", 2), Command::op("imitator clear", 2),
            Command::op("imitator pause", 2), Command::op("imitator resume", 2),
            Command::op("imitator reset", 2),
        ]);
    }

    fn run_mod_command(&self, host: &mut dyn ServerHost, event: &mut RunModCommandEvent<'_>) -> Flow {
        self.command(host, event)
    }

    fn server_tick(&self, host: &mut dyn ServerHost, event: &mut ServerTickEvent<'_>) {
        if !matches!(event.phase, ServerTickPhase::ServerTickEnd { .. }) { return; }
        let players = host.players().server_players();
        let mut actions = Vec::new();
        {
            let mut states = self.encounters.lock().unwrap();
            for player in players {
                let uuid = player.uuid();
                let Some(name) = player.name(&*host) else { continue; };
                if !valid_player_name(&name) { continue; }
                let state = states.entry(uuid).or_insert_with(|| Encounter::new(uuid));
                if state.paused { continue; }
                state.ticks = state.ticks.saturating_add(1);
                let tag = tag_for(uuid);
                match state.phase {
                    // 30 seconds at 20 server ticks per second.
                    Phase::Waiting if state.ticks >= 600 => {
                        state.phase = Phase::Watching; state.ticks = 0;
                        actions.push(TickAction::SpawnWatcher(name, tag, uuid));
                    }
                    Phase::Watching if state.ticks >= state.watch_ticks => {
                        state.phase = Phase::Stalking; state.ticks = 0;
                        actions.push(TickAction::RepositionWatcher(name, tag));
                    }
                    Phase::Stalking if state.ticks >= state.stalk_ticks => {
                        state.phase = Phase::Chasing; state.ticks = 0;
                        actions.push(TickAction::Reveal(name, tag));
                    }
                    Phase::Chasing if state.ticks >= 6_000 => {
                        state.phase = Phase::Waiting; state.ticks = 0;
                        actions.push(TickAction::Cleanup(tag));
                    }
                    _ => {}
                }
            }
        }
        for action in actions {
            match action {
                TickAction::SpawnWatcher(name, tag, uuid) => spawn_watcher(host, &name, &tag, uuid),
                TickAction::RepositionWatcher(name, tag) => reposition_watcher(host, &name, &tag),
                TickAction::Reveal(name, tag) => reveal_imitator(host, &name, &tag),
                TickAction::Cleanup(tag) => cleanup(host, &tag),
            }
        }
    }

    fn client_tick_post(&self, host: &mut dyn ClientHost, _: &mut ClientTickPostEvent) {
        // Match the local player's UUID against the same resolved skin list used by the Tab overlay.
        let current = host.local_player().and_then(|player| {
            let uuid = player.uuid();
            host.client_session().client_player_skins()
                .and_then(|skins| skins.entries.into_iter().find(|entry| entry.uuid == uuid))
        }).map(|skin| LocalDisguiseSkin {
            texture: skin.skin,
            slim: skin.slim,
            show_hat: skin.show_hat,
        });
        *LOCAL_DISGUISE_SKIN.lock().unwrap() = current;
    }

    fn register_entity_renderers(&self, _context: &RegistrationContext, event: &mut RegisterEntityRenderersEvent<'_>) {
        event.renderers.register(WATCHER.into(), Arc::new(WatcherRenderer));
        event.renderers.register(IMITATOR.into(), Arc::new(ImitatorRenderer));
    }
}

// Each CubeFace uses the player's real 64x64 skin atlas sprite. UV inputs below are pixels;
// Horizon's model-draw API measures UVs in 16-texel units, so convert pixels by /4.
fn skin_faces<'a>(sprite: &'a str, uv: [[f32; 4]; 6]) -> [Option<CubeFace<'a>>; 6] {
    std::array::from_fn(|i| Some(CubeFace::new(sprite).with_uv(uv[i].map(|v| v / 4.0))))
}

fn skin_box(
    draw: &mut dyn BlockEntityDrawContext,
    sprite: &str,
    from: [f32; 3],
    to: [f32; 3],
    uv: [[f32; 4]; 6],
) {
    let _ = draw.cube(from, to, skin_faces(sprite, uv), 0xFFFFFF);
}

const HEAD_UV: [[f32; 4]; 6] = [
    [16.0, 8.0, 24.0, 16.0], // down
    [8.0, 0.0, 16.0, 8.0],   // up
    [8.0, 8.0, 16.0, 16.0],  // front
    [24.0, 8.0, 32.0, 16.0], // back
    [0.0, 8.0, 8.0, 16.0],   // left
    [16.0, 8.0, 24.0, 16.0], // right
];
const HEAD_HAT_UV: [[f32; 4]; 6] = [
    [48.0, 8.0, 56.0, 16.0],
    [40.0, 0.0, 48.0, 8.0],
    [40.0, 8.0, 48.0, 16.0],
    [56.0, 8.0, 64.0, 16.0],
    [32.0, 8.0, 40.0, 16.0],
    [48.0, 8.0, 56.0, 16.0],
];
const JACKET_UV: [[f32; 4]; 6] = [
    [28.0, 44.0, 36.0, 48.0], [20.0, 32.0, 28.0, 36.0],
    [20.0, 36.0, 28.0, 48.0], [32.0, 36.0, 40.0, 48.0],
    [16.0, 36.0, 20.0, 48.0], [28.0, 36.0, 32.0, 48.0],
];
const RIGHT_SLEEVE_UV: [[f32; 4]; 6] = [
    [44.0, 44.0, 48.0, 48.0], [44.0, 32.0, 48.0, 36.0],
    [44.0, 36.0, 48.0, 48.0], [52.0, 36.0, 56.0, 48.0],
    [40.0, 36.0, 44.0, 48.0], [48.0, 36.0, 52.0, 48.0],
];
const RIGHT_SLEEVE_SLIM_UV: [[f32; 4]; 6] = [
    [43.0, 44.0, 46.0, 48.0], [44.0, 32.0, 47.0, 36.0],
    [44.0, 36.0, 47.0, 48.0], [51.0, 36.0, 54.0, 48.0],
    [40.0, 36.0, 44.0, 48.0], [47.0, 36.0, 51.0, 48.0],
];
const LEFT_SLEEVE_UV: [[f32; 4]; 6] = [
    [52.0, 60.0, 56.0, 64.0], [52.0, 48.0, 56.0, 52.0],
    [52.0, 52.0, 56.0, 64.0], [60.0, 52.0, 64.0, 64.0],
    [48.0, 52.0, 52.0, 64.0], [56.0, 52.0, 60.0, 64.0],
];
const LEFT_SLEEVE_SLIM_UV: [[f32; 4]; 6] = [
    [52.0, 60.0, 55.0, 64.0], [52.0, 48.0, 55.0, 52.0],
    [52.0, 52.0, 55.0, 64.0], [61.0, 52.0, 64.0, 64.0],
    [48.0, 52.0, 52.0, 64.0], [55.0, 52.0, 59.0, 64.0],
];
const RIGHT_PANTS_UV: [[f32; 4]; 6] = [
    [4.0, 44.0, 8.0, 48.0], [4.0, 32.0, 8.0, 36.0],
    [4.0, 36.0, 8.0, 48.0], [12.0, 36.0, 16.0, 48.0],
    [0.0, 36.0, 4.0, 48.0], [8.0, 36.0, 12.0, 48.0],
];
const LEFT_PANTS_UV: [[f32; 4]; 6] = [
    [4.0, 60.0, 8.0, 64.0], [4.0, 48.0, 8.0, 52.0],
    [4.0, 52.0, 8.0, 64.0], [12.0, 52.0, 16.0, 64.0],
    [0.0, 52.0, 4.0, 64.0], [8.0, 52.0, 12.0, 64.0],
];

const BODY_UV: [[f32; 4]; 6] = [
    [28.0, 28.0, 36.0, 32.0],
    [20.0, 16.0, 28.0, 20.0],
    [20.0, 20.0, 28.0, 32.0],
    [32.0, 20.0, 40.0, 32.0],
    [16.0, 20.0, 20.0, 32.0],
    [28.0, 20.0, 32.0, 32.0],
];
const RIGHT_ARM_UV: [[f32; 4]; 6] = [
    [44.0, 28.0, 48.0, 32.0], [44.0, 16.0, 48.0, 20.0],
    [44.0, 20.0, 48.0, 32.0], [52.0, 20.0, 56.0, 32.0],
    [40.0, 20.0, 44.0, 32.0], [48.0, 20.0, 52.0, 32.0],
];
const RIGHT_ARM_SLIM_UV: [[f32; 4]; 6] = [
    [43.0, 28.0, 46.0, 32.0], [44.0, 16.0, 47.0, 20.0],
    [44.0, 20.0, 47.0, 32.0], [51.0, 20.0, 54.0, 32.0],
    [40.0, 20.0, 44.0, 32.0], [47.0, 20.0, 51.0, 32.0],
];
const LEFT_ARM_UV: [[f32; 4]; 6] = [
    [36.0, 60.0, 40.0, 64.0], [36.0, 48.0, 40.0, 52.0],
    [36.0, 52.0, 40.0, 64.0], [44.0, 52.0, 48.0, 64.0],
    [32.0, 52.0, 36.0, 64.0], [40.0, 52.0, 44.0, 64.0],
];
const LEFT_ARM_SLIM_UV: [[f32; 4]; 6] = [
    [36.0, 60.0, 39.0, 64.0], [36.0, 48.0, 39.0, 52.0],
    [36.0, 52.0, 39.0, 64.0], [44.0, 52.0, 47.0, 64.0],
    [32.0, 52.0, 36.0, 64.0], [39.0, 52.0, 43.0, 64.0],
];
const RIGHT_LEG_UV: [[f32; 4]; 6] = [
    [4.0, 28.0, 8.0, 32.0],
    [4.0, 16.0, 8.0, 20.0],
    [4.0, 20.0, 8.0, 32.0],
    [12.0, 20.0, 16.0, 32.0],
    [0.0, 20.0, 4.0, 32.0],
    [8.0, 20.0, 12.0, 32.0],
];
const LEFT_LEG_UV: [[f32; 4]; 6] = [
    [20.0, 60.0, 24.0, 64.0],
    [20.0, 48.0, 24.0, 52.0],
    [20.0, 52.0, 24.0, 64.0],
    [28.0, 52.0, 32.0, 64.0],
    [16.0, 52.0, 20.0, 64.0],
    [24.0, 52.0, 28.0, 64.0],
];

struct WatcherRenderer;
impl EntityRenderer for WatcherRenderer {
    fn submit(&self, entity: &EntityRenderState, draw: &mut dyn BlockEntityDrawContext) -> Result<(), String> {
        let skin = LOCAL_DISGUISE_SKIN.lock().unwrap().clone().unwrap_or(LocalDisguiseSkin {
            texture: "entity/player/wide/steve".to_owned(),
            slim: false,
            show_hat: true,
        });
        let sprite = skin.texture.as_str();
        let arm_width = if skin.slim { 3.0 } else { 4.0 };
        draw.rotate_about([0.0, 1.0, 0.0], -entity.yaw, [0.0; 3]);
        let gait = entity.living.map(|v| (v.walk_animation_pos * 0.7).sin() * 2.0).unwrap_or(0.0);

        skin_box(draw, sprite, [-4.0, 24.0, -4.0], [4.0, 32.0, 4.0], HEAD_UV);
        skin_box(draw, sprite, [-4.0, 12.0, -2.0], [4.0, 24.0, 2.0], BODY_UV);
        skin_box(draw, sprite, [-4.125, 11.875, -2.125], [4.125, 24.125, 2.125], JACKET_UV);

        draw.push();
        draw.rotate_about([0.0, 0.0, 1.0], gait, [-4.0, 24.0, 0.0]);
        skin_box(draw, sprite, [-4.0 - arm_width, 12.0, -2.0], [-4.0, 24.0, 2.0], if skin.slim { RIGHT_ARM_SLIM_UV } else { RIGHT_ARM_UV });
        skin_box(draw, sprite, [-4.125 - arm_width, 11.875, -2.125], [-3.875, 24.125, 2.125], if skin.slim { RIGHT_SLEEVE_SLIM_UV } else { RIGHT_SLEEVE_UV });
        draw.pop();

        draw.push();
        draw.rotate_about([0.0, 0.0, 1.0], -gait, [4.0, 24.0, 0.0]);
        skin_box(draw, sprite, [4.0, 12.0, -2.0], [4.0 + arm_width, 24.0, 2.0], if skin.slim { LEFT_ARM_SLIM_UV } else { LEFT_ARM_UV });
        skin_box(draw, sprite, [3.875, 11.875, -2.125], [4.125 + arm_width, 24.125, 2.125], if skin.slim { LEFT_SLEEVE_SLIM_UV } else { LEFT_SLEEVE_UV });
        draw.pop();

        draw.push();
        draw.rotate_about([1.0, 0.0, 0.0], -gait, [-2.0, 12.0, 0.0]);
        skin_box(draw, sprite, [-4.0, 0.0, -2.0], [0.0, 12.0, 2.0], RIGHT_LEG_UV);
        skin_box(draw, sprite, [-4.125, -0.125, -2.125], [0.125, 12.125, 2.125], RIGHT_PANTS_UV);
        draw.pop();

        draw.push();
        draw.rotate_about([1.0, 0.0, 0.0], gait, [2.0, 12.0, 0.0]);
        skin_box(draw, sprite, [0.0, 0.0, -2.0], [4.0, 12.0, 2.0], LEFT_LEG_UV);
        skin_box(draw, sprite, [-0.125, -0.125, -2.125], [4.125, 12.125, 2.125], LEFT_PANTS_UV);
        draw.pop();

        if skin.show_hat {
            skin_box(draw, sprite, [-4.25, 24.0, -4.25], [4.25, 32.25, 4.25], HEAD_HAT_UV);
        }
        Ok(())
    }
}

struct ImitatorRenderer;
impl EntityRenderer for ImitatorRenderer {
    fn submit(&self, entity: &EntityRenderState, draw: &mut dyn BlockEntityDrawContext) -> Result<(), String> {
        let face = Some(CubeFace::new("the_imitator:entity/imitator"));
        draw.rotate_about([0.0, 1.0, 0.0], -entity.yaw, [0.0; 3]);
        let gait = entity.living.map(|v| (v.walk_animation_pos * 0.7).sin() * 2.0).unwrap_or(0.0);
        let _ = draw.cube([-3.5, 23.0, -2.5], [3.5, 31.0, 2.5], [face; 6], 0xFFFFFF);
        let _ = draw.cube([-3.0, 11.0, -2.0], [3.0, 23.0, 2.0], [face; 6], 0xD7D7D7);
        draw.push(); draw.rotate_about([0.0, 0.0, 1.0], gait, [-4.5, 22.0, 0.0]);
        let _ = draw.cube([-6.0, 1.0, -1.8], [-4.0, 23.0, 1.8], [face; 6], 0xBFC8C6); draw.pop();
        draw.push(); draw.rotate_about([0.0, 0.0, 1.0], -gait, [4.5, 22.0, 0.0]);
        let _ = draw.cube([4.0, 1.0, -1.8], [6.0, 23.0, 1.8], [face; 6], 0xBFC8C6); draw.pop();
        draw.push(); draw.rotate_about([1.0, 0.0, 0.0], -gait, [-1.8, 10.0, 0.0]);
        let _ = draw.cube([-3.0, 0.0, -2.0], [-0.5, 11.0, 2.0], [face; 6], 0xC4CBC9); draw.pop();
        draw.push(); draw.rotate_about([1.0, 0.0, 0.0], gait, [1.8, 10.0, 0.0]);
        let _ = draw.cube([0.5, 0.0, -2.0], [3.0, 11.0, 2.0], [face; 6], 0xC4CBC9); draw.pop();
        let _ = draw.cube([-0.8, 15.0, -2.2], [0.8, 20.0, -2.0], [face; 6], 0xB01520);
        Ok(())
    }
}