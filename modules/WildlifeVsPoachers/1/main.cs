function WildlifeVsPoachers::create( %this )
{
    WildlifeVsPoachers.mapSize = 4000;
    WildlifeVsPoachers.halfMap = WildlifeVsPoachers.mapSize * 0.5;
    WildlifeVsPoachers.cameraWidth = 120;
    WildlifeVsPoachers.cameraHeight = 90;
    WildlifeVsPoachers.playerSpeed = 55;
    WildlifeVsPoachers.playerAttackRange = 12;
    WildlifeVsPoachers.playerStompRange = 18;
    WildlifeVsPoachers.maxLives = 10;

    WildlifeVsPoachers.bindInputs();
    WildlifeVsPoachers.reset();
}

function WildlifeVsPoachers::destroy( %this )
{
    WildlifeVsPoachers.unbindInputs();
    WildlifeVsPoachers.cancelLoop();
}

function WildlifeVsPoachers::reset( %this )
{
    %this.cancelLoop();
    SandboxScene.clear();

    if ( isObject( WildlifeVsPoachers.poachers ) )
        WildlifeVsPoachers.poachers.delete();
    WildlifeVsPoachers.poachers = new SimSet();

    if ( isObject( WildlifeVsPoachers.grassPatches ) )
        WildlifeVsPoachers.grassPatches.delete();
    WildlifeVsPoachers.grassPatches = new SimSet();

    WildlifeVsPoachers.state = "splash";
    WildlifeVsPoachers.playerChoice = "";
    WildlifeVsPoachers.remainingPoachers = 0;
    WildlifeVsPoachers.gameEndType = "";
    WildlifeVsPoachers.left = 0;
    WildlifeVsPoachers.right = 0;
    WildlifeVsPoachers.up = 0;
    WildlifeVsPoachers.down = 0;

    SandboxWindow.setCameraSize( WildlifeVsPoachers.cameraWidth, WildlifeVsPoachers.cameraHeight );
    SandboxWindow.setCameraAngle( 0 );
    SandboxWindow.setCameraPosition( 0, 0 );
    SandboxWindow.setViewLimitOff();

    %this.createBackdrop( "black" );
    %this.createOverlayText( "WILDLIFE VS. POACHERS\n\nDefend the wilderness", 3, "White" );

    WildlifeVsPoachers.stateDeadline = getSimTime() + 8000;
    %this.scheduleLoop();
}

function WildlifeVsPoachers::scheduleLoop( %this )
{
    %this.cancelLoop();
    WildlifeVsPoachers.loopSchedule = %this.schedule( 33, "loop" );
}

function WildlifeVsPoachers::cancelLoop( %this )
{
    if ( WildlifeVsPoachers.loopSchedule !$= "" )
        cancel( WildlifeVsPoachers.loopSchedule );
    WildlifeVsPoachers.loopSchedule = "";
}

function WildlifeVsPoachers::loop( %this )
{
    if ( WildlifeVsPoachers.state $= "splash" )
    {
        if ( getSimTime() >= WildlifeVsPoachers.stateDeadline )
            %this.startSelectionScreen();
    }
    else if ( WildlifeVsPoachers.state $= "gameplay" )
    {
        %this.updatePlayer();
        %this.updatePoachers();
        %this.updateBullets();
        %this.updateCamera();
        %this.updateHud();
    }
    else if ( WildlifeVsPoachers.state $= "end" )
    {
        if ( !WildlifeVsPoachers.showReplayPrompt && getSimTime() >= WildlifeVsPoachers.stateDeadline )
            %this.showReplayPrompt();
    }

    %this.scheduleLoop();
}

function WildlifeVsPoachers::createBackdrop( %this, %mode )
{
    if ( isObject( WildlifeVsPoachers.backdrop ) )
        WildlifeVsPoachers.backdrop.delete();

    %backdrop = new Sprite();
    %backdrop.BodyType = "static";
    %backdrop.Position = "0 0";
    %backdrop.Size = "500 500";
    %backdrop.Image = "ToyAssets:highlightBackground";
    %backdrop.SceneLayer = 31;
    %backdrop.SceneGroup = 31;

    if ( %mode $= "white" )
        %backdrop.BlendColor = "White";
    else if ( %mode $= "savannah" )
        %backdrop.BlendColor = "Khaki";
    else if ( %mode $= "win" )
        %backdrop.BlendColor = "DarkOliveGreen";
    else if ( %mode $= "loss" )
        %backdrop.BlendColor = "FireBrick";
    else
        %backdrop.BlendColor = "Black";

    SandboxScene.add( %backdrop );
    WildlifeVsPoachers.backdrop = %backdrop;
}

function WildlifeVsPoachers::createOverlayText( %this, %text, %fontSize, %color )
{
    if ( isObject( WildlifeVsPoachers.overlayText ) )
        WildlifeVsPoachers.overlayText.delete();

    %label = new ImageFont();
    %label.Image = "ToyAssets:Font";
    %label.Position = "0 0";
    %label.FontSize = %fontSize SPC %fontSize;
    %label.TextAlignment = "Center";
    %label.Text = %text;
    %label.BlendColor = %color;
    %label.SceneLayer = 0;
    %label.SceneGroup = 30;
    SandboxScene.add( %label );

    WildlifeVsPoachers.overlayText = %label;
}

function WildlifeVsPoachers::startSelectionScreen( %this )
{
    WildlifeVsPoachers.state = "selection";
    SandboxScene.clear();
    %this.createBackdrop( "white" );
    %this.createOverlayText( "Choose Your Guardian\n\nPress E for Elephant\nPress R for Rhino", 2.3, "Black" );
}

function WildlifeVsPoachers::beginGameplay( %this, %choice )
{
    WildlifeVsPoachers.state = "gameplay";
    WildlifeVsPoachers.playerChoice = %choice;
    WildlifeVsPoachers.lives = WildlifeVsPoachers.maxLives;

    if ( isObject( WildlifeVsPoachers.overlayText ) )
        WildlifeVsPoachers.overlayText.delete();

    SandboxScene.clear();
    %this.createBackdrop( "savannah" );
    %this.createWorldBounds();
    %this.spawnEnvironment();
    %this.spawnPlayer();
    %this.spawnPoachers();
    %this.createHud();

    SandboxWindow.setViewLimitOn( -WildlifeVsPoachers.halfMap, -WildlifeVsPoachers.halfMap, WildlifeVsPoachers.halfMap, WildlifeVsPoachers.halfMap );
}

function WildlifeVsPoachers::createWorldBounds( %this )
{
    %bounds = new SceneObject();
    %bounds.BodyType = "static";
    %bounds.SceneLayer = 29;
    %bounds.SceneGroup = 29;
    %half = WildlifeVsPoachers.halfMap;
    %bounds.createEdgeCollisionShape( -%half, -%half, %half, -%half );
    %bounds.createEdgeCollisionShape( -%half, %half, %half, %half );
    %bounds.createEdgeCollisionShape( -%half, -%half, -%half, %half );
    %bounds.createEdgeCollisionShape( %half, -%half, %half, %half );
    SandboxScene.add( %bounds );
}

function WildlifeVsPoachers::spawnEnvironment( %this )
{
    %half = WildlifeVsPoachers.halfMap - 20;

    for ( %i = 0; %i < 160; %i++ )
        %this.createObstacle( "bush", getRandomF( -%half, %half ), getRandomF( -%half, %half ) );

    for ( %i = 0; %i < 120; %i++ )
        %this.createObstacle( "tree", getRandomF( -%half, %half ), getRandomF( -%half, %half ) );

    for ( %i = 0; %i < 100; %i++ )
    {
        %grass = new Sprite();
        %grass.class = "WVPGrass";
        %grass.BodyType = "static";
        %grass.Image = "ToyAssets:Tiles";
        %grass.Frame = 9;
        %grass.BlendColor = "LimeGreen";
        %grass.Size = "8 8";
        %grass.Position = getRandomF( -%half, %half ) SPC getRandomF( -%half, %half );
        %grass.SceneLayer = 24;
        %grass.SceneGroup = 24;
        %grass.PickingAllowed = true;
        SandboxScene.add( %grass );
        WildlifeVsPoachers.grassPatches.add( %grass );
    }
}

function WildlifeVsPoachers::createObstacle( %this, %type, %x, %y )
{
    %obj = new Sprite();
    %obj.BodyType = "static";
    %obj.Image = "ToyAssets:Tiles";
    %obj.Frame = 1;
    %obj.Position = %x SPC %y;
    %obj.SceneLayer = 23;
    %obj.SceneGroup = 23;

    if ( %type $= "tree" )
    {
        %obj.class = "WVPTree";
        %obj.Size = "12 18";
        %obj.BlendColor = "DarkGreen";
    }
    else
    {
        %obj.class = "WVPBush";
        %obj.Size = "10 10";
        %obj.BlendColor = "ForestGreen";
    }

    %obj.createPolygonBoxCollisionShape( getWord(%obj.Size,0), getWord(%obj.Size,1) );
    
    SandboxScene.add( %obj );
    return %obj;
}

function WildlifeVsPoachers::spawnPlayer( %this )
{
    %player = new Sprite();
    %player.class = "WVPPlayer";
    %player.BodyType = "dynamic";
    %player.Image = "ToyAssets:Football";
    %player.Size = "10 10";
    %player.Position = "0 0";
    %player.SceneLayer = 15;
    %player.SceneGroup = 15;
    %player.createCircleCollisionShape( 5 );
    %player.setFixedAngle( true );

    if ( WildlifeVsPoachers.playerChoice $= "Elephant" )
        %player.BlendColor = "LightGray";
    else
        %player.BlendColor = "DimGray";

    SandboxScene.add( %player );

    WildlifeVsPoachers.player = %player;
    WildlifeVsPoachers.playerHealth = 100;
}

function WildlifeVsPoachers::spawnPoachers( %this )
{
    %count = getRandom( 8, 20 );
    WildlifeVsPoachers.remainingPoachers = %count;

    for ( %i = 0; %i < %count; %i++ )
    {
        %poacher = new Sprite();
        %poacher.class = "WVPPoacher";
        %poacher.BodyType = "dynamic";
        %poacher.Image = "ToyAssets:Crosshair3";
        %poacher.Size = "8 8";
        %poacher.BlendColor = "OrangeRed";
        %poacher.SceneLayer = 14;
        %poacher.SceneGroup = 14;
        %poacher.createCircleCollisionShape( 4 );
        %poacher.setFixedAngle( true );
        %poacher.health = 100;
        %poacher.shootCooldown = getRandom( 200, 800 );

        %px = getRandomF( -WildlifeVsPoachers.halfMap + 30, WildlifeVsPoachers.halfMap - 30 );
        %py = getRandomF( -WildlifeVsPoachers.halfMap + 30, WildlifeVsPoachers.halfMap - 30 );
        %poacher.Position = %px SPC %py;

        SandboxScene.add( %poacher );
        WildlifeVsPoachers.poachers.add( %poacher );

        %this.createHealthBar( %poacher, "poacher" );
    }
}

function WildlifeVsPoachers::createHud( %this )
{
    %this.createHealthBar( WildlifeVsPoachers.player, "player" );

    if ( isObject( WildlifeVsPoachers.hudText ) )
        WildlifeVsPoachers.hudText.delete();

    %hud = new ImageFont();
    %hud.Image = "ToyAssets:Font";
    %hud.FontSize = "1.2 1.2";
    %hud.TextAlignment = "Left";
    %hud.Position = "-55 40";
    %hud.SceneLayer = 1;
    %hud.SceneGroup = 1;
    %hud.Text = "";
    SandboxScene.add( %hud );
    WildlifeVsPoachers.hudText = %hud;
}

function WildlifeVsPoachers::createHealthBar( %this, %target, %type )
{
    %bar = new Sprite();
    %bar.class = "WVPHealthBar";
    %bar.BodyType = "static";
    %bar.Image = "ToyAssets:highlightBackground";
    %bar.Size = "10 1.2";
    %bar.SceneLayer = 2;
    %bar.SceneGroup = 2;
    %bar.BlendColor = "Lime";
    SandboxScene.add( %bar );

    if ( %type $= "player" )
        WildlifeVsPoachers.playerHealthBar = %bar;
    else
        %target.healthBar = %bar;
}

function WildlifeVsPoachers::updatePlayer( %this )
{
    %player = WildlifeVsPoachers.player;
    if ( !isObject( %player ) )
        return;

    %vx = WildlifeVsPoachers.right - WildlifeVsPoachers.left;
    %vy = WildlifeVsPoachers.up - WildlifeVsPoachers.down;

    if ( %vx != 0 || %vy != 0 )
    {
        %len = mSqrt( (%vx * %vx) + (%vy * %vy) );
        %vx = ( %vx / %len ) * WildlifeVsPoachers.playerSpeed;
        %vy = ( %vy / %len ) * WildlifeVsPoachers.playerSpeed;
    }

    %player.setLinearVelocity( %vx SPC %vy );

    %pos = %player.Position;
    WildlifeVsPoachers.playerHealthBar.Position = getWord( %pos, 0 ) SPC ( getWord( %pos, 1 ) + 8 );
    WildlifeVsPoachers.playerHealthBar.Size = (10 * (WildlifeVsPoachers.playerHealth / 100)) SPC 1.2;
}

function WildlifeVsPoachers::updatePoachers( %this )
{
    %count = WildlifeVsPoachers.poachers.getCount();
    for ( %i = 0; %i < %count; %i++ )
    {
        %poacher = WildlifeVsPoachers.poachers.getObject( %i );
        if ( !isObject( %poacher ) )
            continue;

        %target = WildlifeVsPoachers.player.Position;
        %myPos = %poacher.Position;
        %dirX = getWord( %target, 0 ) - getWord( %myPos, 0 );
        %dirY = getWord( %target, 1 ) - getWord( %myPos, 1 );
        %dist = mSqrt( (%dirX * %dirX) + (%dirY * %dirY) );

        %speed = 22;
        if ( %dist > 0.1 )
        {
            %dirX = %dirX / %dist;
            %dirY = %dirY / %dist;
        }

        // Lightweight pathfinding behavior with obstacle avoidance.
        %checkX = getWord( %myPos, 0 ) + ( %dirX * 10 );
        %checkY = getWord( %myPos, 1 ) + ( %dirY * 10 );
        %obstacles = SandboxScene.pickCircle( %checkX SPC %checkY, 3, "", "23", "collision" );
        if ( %obstacles.Count > 0 )
        {
            %dirX = -%dirY;
            if ( getWord( %target, 0 ) >= getWord( %myPos, 0 ) )
            %dirY = mAbs( %dirX );
        else
            %dirY = -mAbs( %dirX );
        }

        %poacher.setLinearVelocity( (%dirX * %speed) SPC (%dirY * %speed) );

        %poacher.shootCooldown -= 33;
        if ( %poacher.shootCooldown <= 0 && %dist < 140 )
        {
            if ( %this.hasLineOfSight( %myPos, %target, WildlifeVsPoachers.player ) )
                %this.createBullet( %myPos, %target );
            %poacher.shootCooldown = getRandom( 400, 1200 );
        }

        if ( isObject( %poacher.healthBar ) )
        {
            %poacher.healthBar.Position = getWord( %myPos, 0 ) SPC ( getWord( %myPos, 1 ) + 6 );
            %poacher.healthBar.Size = (8 * (%poacher.health / 100)) SPC 1;
            if ( %poacher.health > 40 )
                %poacher.healthBar.BlendColor = "Lime";
            else
                %poacher.healthBar.BlendColor = "Yellow";
        }
    }
}

function WildlifeVsPoachers::hasLineOfSight( %this, %fromPos, %toPos, %targetObject )
{
    %picked = SandboxScene.pickRay( %fromPos, %toPos, "", "", "collision" );
    %pickCount = %picked.Count;
    for ( %n = 0; %n < %pickCount; %n++ )
    {
        %obj = getWord( %picked, %n );
        if ( %obj == %targetObject )
            return true;

        if ( %obj.class $= "WVPBush" || %obj.class $= "WVPTree" )
            return false;
    }

    return true;
}

function WildlifeVsPoachers::createBullet( %this, %fromPos, %toPos )
{
    %bullet = new Sprite();
    %bullet.class = "WVPBullet";
    %bullet.BodyType = "dynamic";
    %bullet.Image = "ToyAssets:Crosshair2";
    %bullet.Size = "2 2";
    %bullet.BlendColor = "Gold";
    %bullet.SceneLayer = 13;
    %bullet.SceneGroup = 13;
    %bullet.createCircleCollisionShape( 1 );
    %bullet.CollisionCallback = true;
    %bullet.lifetimeMs = 3000;
    %bullet.spawnTime = getSimTime();
    %bullet.Position = %fromPos;

    %dx = getWord( %toPos, 0 ) - getWord( %fromPos, 0 );
    %dy = getWord( %toPos, 1 ) - getWord( %fromPos, 1 );
    %len = mSqrt( (%dx * %dx) + (%dy * %dy) );
    if ( %len <= 0.01 )
        %len = 1;

    %bullet.setLinearVelocity( ( %dx / %len ) * 120 SPC ( %dy / %len ) * 120 );
    SandboxScene.add( %bullet );
}

function WildlifeVsPoachers::updateBullets( %this )
{
    %picked = SandboxScene.pickArea( "-2100 -2100", "2100 2100", "", "13", "collision" );
    %count = %picked.Count;
    for ( %i = 0; %i < %count; %i++ )
    {
        %bullet = getWord( %picked, %i );
        if ( !isObject( %bullet ) )
            continue;

        if ( getSimTime() - %bullet.spawnTime > %bullet.lifetimeMs )
            %bullet.safeDelete();
    }
}

function WVPBullet::onCollision( %this, %object, %collisionDetails )
{
    if ( !isObject( %this ) )
        return;

    if ( %object.class $= "WVPPlayer" )
    {
        WildlifeVsPoachers.playerHealth -= 20;
        if ( WildlifeVsPoachers.playerHealth <= 0 )
            WildlifeVsPoachers.playerDied();
    }

    if ( %object.class !$= "WVPPoacher" )
        %this.safeDelete();
}

function WildlifeVsPoachers::playerDied( %this )
{
    WildlifeVsPoachers.lives--;
    if ( WildlifeVsPoachers.lives <= 0 )
    {
        %this.endGame( "loss" );
        return;
    }

    WildlifeVsPoachers.playerHealth = 100;
    WildlifeVsPoachers.player.Position = "0 0";
    WildlifeVsPoachers.player.setLinearVelocity( "0 0" );
}

function WildlifeVsPoachers::updateCamera( %this )
{
    %pos = WildlifeVsPoachers.player.Position;
    %x = getWord( %pos, 0 );
    %y = getWord( %pos, 1 );

    %halfW = WildlifeVsPoachers.cameraWidth * 0.5;
    %halfH = WildlifeVsPoachers.cameraHeight * 0.5;

    %x = mClampF( %x, -WildlifeVsPoachers.halfMap + %halfW, WildlifeVsPoachers.halfMap - %halfW );
    %y = mClampF( %y, -WildlifeVsPoachers.halfMap + %halfH, WildlifeVsPoachers.halfMap - %halfH );

    SandboxWindow.setCameraPosition( %x, %y );
}

function WildlifeVsPoachers::updateHud( %this )
{
    %hud = WildlifeVsPoachers.hudText;
    if ( !isObject( %hud ) )
        return;

    %cam = SandboxWindow.getCameraPosition();
    %hud.Position = (getWord( %cam, 0 ) - 55) SPC (getWord( %cam, 1 ) + 40);
    %hud.Text = "Role:" SPC WildlifeVsPoachers.playerChoice NL "Health:" SPC mFloor( WildlifeVsPoachers.playerHealth ) @ "%" NL "Lives:" SPC WildlifeVsPoachers.lives NL "Poachers Left:" SPC WildlifeVsPoachers.remainingPoachers;
}

function WildlifeVsPoachers::damagePoachersNear( %this, %range, %damage )
{
    %playerPos = WildlifeVsPoachers.player.Position;
    %targets = SandboxScene.pickCircle( %playerPos, %range, "", "14", "collision" );
    %count = %targets.Count;

    for ( %i = 0; %i < %count; %i++ )
    {
        %poacher = getWord( %targets, %i );
        if ( !isObject( %poacher ) )
            continue;
        if ( %poacher.class !$= "WVPPoacher" )
            continue;
        if ( !%this.hasLineOfSight( %playerPos, %poacher.Position, %poacher ) )
            continue;

        %poacher.health -= %damage;
        if ( %poacher.health <= 0 )
            %this.removePoacher( %poacher );
    }
}

function WildlifeVsPoachers::removePoacher( %this, %poacher )
{
    if ( isObject( %poacher.healthBar ) )
        %poacher.healthBar.safeDelete();

    %poacher.safeDelete();
    WildlifeVsPoachers.remainingPoachers--;

    if ( WildlifeVsPoachers.remainingPoachers <= 0 )
        %this.endGame( "win" );
}

function WildlifeVsPoachers::eatGrass( %this )
{
    %playerPos = WildlifeVsPoachers.player.Position;
    %grass = SandboxScene.pickCircle( %playerPos, 8, "", "24", "collision" );
    if ( %grass.Count <= 0 )
        return;

    %patch = getWord( %grass, 0 );
    if ( isObject( %patch ) )
    {
        %patch.safeDelete();
        WildlifeVsPoachers.playerHealth = mClampF( WildlifeVsPoachers.playerHealth + 25, 0, 100 );
    }
}

function WildlifeVsPoachers::endGame( %this, %result )
{
    WildlifeVsPoachers.state = "end";
    WildlifeVsPoachers.gameEndType = %result;
    WildlifeVsPoachers.showReplayPrompt = false;
    WildlifeVsPoachers.stateDeadline = getSimTime() + 8000;

    SandboxWindow.setCameraPosition( 0, 0 );
    SandboxWindow.setViewLimitOff();

    SandboxScene.clear();
    %this.createBackdrop( %result );

    %banner = "";
    if ( %result $= "win" )
        if ( WildlifeVsPoachers.playerChoice $= "Elephant" )
            %banner = "spr_win_elephant";
        else
            %banner = "spr_win_rhino";
    else
        if ( WildlifeVsPoachers.playerChoice $= "Elephant" )
            %banner = "spr_loss_elephant";
        else
            %banner = "spr_loss_rhino";

    %this.createOverlayText( %banner NL NL "Please wait...", 2.2, "White" );
}

function WildlifeVsPoachers::showReplayPrompt( %this )
{
    WildlifeVsPoachers.showReplayPrompt = true;
    WildlifeVsPoachers.overlayText.Text = WildlifeVsPoachers.overlayText.Text NL NL "Play again? Y/N";
}

function WildlifeVsPoachers::bindInputs( %this )
{
    GlobalActionMap.bindCmd( keyboard, "w", "WildlifeVsPoachers.up = 1;", "WildlifeVsPoachers.up = 0;" );
    GlobalActionMap.bindCmd( keyboard, "up", "WildlifeVsPoachers.up = 1;", "WildlifeVsPoachers.up = 0;" );
    GlobalActionMap.bindCmd( keyboard, "s", "WildlifeVsPoachers.down = 1;", "WildlifeVsPoachers.down = 0;" );
    GlobalActionMap.bindCmd( keyboard, "down", "WildlifeVsPoachers.down = 1;", "WildlifeVsPoachers.down = 0;" );
    GlobalActionMap.bindCmd( keyboard, "a", "WildlifeVsPoachers.left = 1;", "WildlifeVsPoachers.left = 0;" );
    GlobalActionMap.bindCmd( keyboard, "left", "WildlifeVsPoachers.left = 1;", "WildlifeVsPoachers.left = 0;" );
    GlobalActionMap.bindCmd( keyboard, "d", "WildlifeVsPoachers.right = 1;", "WildlifeVsPoachers.right = 0;" );
    GlobalActionMap.bindCmd( keyboard, "right", "WildlifeVsPoachers.right = 1;", "WildlifeVsPoachers.right = 0;" );

    GlobalActionMap.bindCmd( keyboard, "space", "WildlifeVsPoachers.handleAttack();", "" );
    GlobalActionMap.bindCmd( keyboard, "v", "WildlifeVsPoachers.handleStomp();", "" );
    GlobalActionMap.bindCmd( keyboard, "e", "WildlifeVsPoachers.handleEatOrSelect();", "" );
    GlobalActionMap.bindCmd( keyboard, "r", "WildlifeVsPoachers.handleRhinoSelect();", "" );
    GlobalActionMap.bindCmd( keyboard, "y", "WildlifeVsPoachers.handleReplayChoice(1);", "" );
    GlobalActionMap.bindCmd( keyboard, "n", "WildlifeVsPoachers.handleReplayChoice(0);", "" );
}

function WildlifeVsPoachers::unbindInputs( %this )
{
    GlobalActionMap.unbind( keyboard, "w" );
    GlobalActionMap.unbind( keyboard, "up" );
    GlobalActionMap.unbind( keyboard, "s" );
    GlobalActionMap.unbind( keyboard, "down" );
    GlobalActionMap.unbind( keyboard, "a" );
    GlobalActionMap.unbind( keyboard, "left" );
    GlobalActionMap.unbind( keyboard, "d" );
    GlobalActionMap.unbind( keyboard, "right" );
    GlobalActionMap.unbind( keyboard, "space" );
    GlobalActionMap.unbind( keyboard, "v" );
    GlobalActionMap.unbind( keyboard, "e" );
    GlobalActionMap.unbind( keyboard, "r" );
    GlobalActionMap.unbind( keyboard, "y" );
    GlobalActionMap.unbind( keyboard, "n" );
}

function WildlifeVsPoachers::handleEatOrSelect( %this )
{
    if ( WildlifeVsPoachers.state $= "selection" )
    {
        %this.beginGameplay( "Elephant" );
        return;
    }

    if ( WildlifeVsPoachers.state $= "gameplay" )
        %this.eatGrass();
}

function WildlifeVsPoachers::handleRhinoSelect( %this )
{
    if ( WildlifeVsPoachers.state $= "selection" )
        %this.beginGameplay( "Rhino" );
}

function WildlifeVsPoachers::handleAttack( %this )
{
    if ( WildlifeVsPoachers.state !$= "gameplay" )
        return;

    %this.damagePoachersNear( WildlifeVsPoachers.playerAttackRange, 35 );
}

function WildlifeVsPoachers::handleStomp( %this )
{
    if ( WildlifeVsPoachers.state !$= "gameplay" )
        return;

    %this.damagePoachersNear( WildlifeVsPoachers.playerStompRange, 55 );
}

function WildlifeVsPoachers::handleReplayChoice( %this, %playAgain )
{
    if ( WildlifeVsPoachers.state !$= "end" || !WildlifeVsPoachers.showReplayPrompt )
        return;

    if ( %playAgain )
        %this.reset();
    else
        quit();
}
