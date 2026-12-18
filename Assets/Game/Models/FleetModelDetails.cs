using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Shared fittings follow the role except where a doctrine repurposes
        // the same hull for a different job.
        static void FitEquipment(Design design, Spec d, Forge b, Finish f)
        {
            Role model = d.Id switch
            {
                "1.battleship3" => Role.Battleship,
                "1.missile4" => Role.Missile,
                "2.silo4" => Role.Silo,
                _ => d.Role
            };
            switch (model)
            {
                case Role.Commander: CommanderOutfit(d, b, f); break;
                case Role.Engineer: EngineerOutfit(design, d, b, f); break;
                case Role.Scout: ScoutOutfit(d, b, f); break;
                case Role.Tank: TankOutfit(d, b, f); break;
                case Role.Heavy: HeavyOutfit(d, b, f); break;
                case Role.Artillery: ArtilleryOutfit(d, b, f); break;
                case Role.AA: AAOutfit(design, d, b, f); break;
                case Role.Shield: ShieldOutfit(d, b, f); break;
                case Role.Radar: RadarOutfit(d, b, f); break;
                case Role.Transport: TransportOutfit(design, d, b, f); break;
                case Role.Fighter: FighterOutfit(d, b, f); break;
                case Role.Bomber: BomberOutfit(d, b, f); break;
                case Role.Gunship: GunshipOutfit(d, b, f); break;
                case Role.TorpedoBomber: TorpedoBomberOutfit(d, b, f); break;
                case Role.Frigate: FrigateOutfit(design, d, b, f); break;
                case Role.Destroyer: DestroyerOutfit(design, d, b, f); break;
                case Role.Cruiser: CruiserOutfit(design, d, b, f); break;
                case Role.Battleship: BattleshipOutfit(design, d, b, f); break;
                case Role.Battlecruiser: BattlecruiserOutfit(design, d, b, f); break;
                case Role.Submarine: SubmarineOutfit(design, d, b, f); break;
                case Role.MissileSub: MissileSubOutfit(design, b, f); break;
                case Role.Carrier: CarrierOutfit(design, d, b, f); break;
                case Role.Extractor: ExtractorOutfit(d, b, f); break;
                case Role.Generator: GeneratorOutfit(d, b, f); break;
                case Role.Hydro: HydroOutfit(b, f); break;
                case Role.Fabricator: FabricatorOutfit(d, b, f); break;
                case Role.MassStorage: MassStorageOutfit(b, f); break;
                case Role.EnergyStorage: EnergyStorageOutfit(d, b, f); break;
                case Role.Factory: FactoryOutfit(d, b, f); break;
                case Role.Station: StationOutfit(d, b, f); break;
                case Role.Staging: StagingOutfit(d, b, f); break;
                case Role.Sonar: SonarOutfit(d, b, f); break;
                case Role.Omni: OmniOutfit(d, b, f); break;
                case Role.Jammer: JammerOutfit(d, b, f); break;
                case Role.Stealth: StealthOutfit(b, f); break;
                case Role.Wall: WallOutfit(b, f); break;
                case Role.Turret: TurretOutfit(d, b, f); break;
                case Role.Torpedo: TorpedoOutfit(d, b, f); break;
                case Role.Interceptor: InterceptorOutfit(d, b, f); break;
                case Role.Silo: SiloOutfit(d, b, f); break;
                case Role.AntiNuke: AntiNukeOutfit(b, f); break;
                case Role.Walker: WalkerOutfit(d, b, f); break;
                case Role.Behemoth: BehemothOutfit(b, f); break;
                case Role.FlyingCarrier: FlyingCarrierOutfit(d, b, f); break;
                case Role.Ark: ArkOutfit(d, b, f); break;
                case Role.Supergun: SupergunOutfit(b, f); break;
                case Role.Reactor: ReactorOutfit(b, f); break;
                case Role.Missile: MissileOutfit(d, b, f); break;
            }
        }

        // Build in the existing mesh frame so the detailing follows its parent
        // through articulation, inspection, construction and wreck rendering.
        static void ModelDetails(Design design, Spec d, Forge b, Finish f)
        {
            // Preserve silhouettes at tactical zoom. Fine deck hardware and
            // smaller vehicles' fittings only need the full mesh.
            bool ship = d.HullLength > 0 && d.Layer != Layer.Sub;
            if (!ship && d.Tier < 4 && d.Role != Role.Commander) b.BeginCloseUp();
            FitEquipment(design, d, b, f);
            if (ship && d.Tier < 4)
            {
                b.BeginCloseUp();
                if (f.Faction == 0) GeuGroundTackle(design, d, b, f);
            }
            switch (d.Id)
            {
                case "1.airradar2": BrigadeBlueStaticDetails(b, f); break;
                case "1.airscout1": BrigadeBriskDetails(b, f); break;
                case "1.airscout3": BrigadeNightBraidDetails(b, f); break;
                case "1.bomber1": BrigadeCricketDetails(b, f); break;
                case "1.bomber3": BrigadeSeamripperDetails(b, f); break;
                case "1.fighter1": BrigadeBreathknifeDetails(b, f); break;
                case "1.fighter2": BrigadeBlackStitchDetails(b, f); break;
                case "1.fighter3": BrigadeSplinterwingDetails(b, f); break;
                case "1.gunship2": BrigadeNeedleRainDetails(b, f); break;
                case "1.navalbomber2": BrigadeBlackSkimmerDetails(b, f); break;
                case "1.torpedobomber2": BrigadeHookwingDetails(b, f); break;
                case "1.transport1": BrigadeQuickstowDetails(b, f); break;
                case "1.transport2": BrigadePathfoldDetails(b, f); break;

                case "1.carrier4": BrigadeBelowTheWakeDetails(d, b, f); break;
                case "1.commander": BrigadeVeilMarshalDetails(b, f); break;
                case "1.missile4": BrigadeCrossCurrentDetails(b, f); break;
                case "1.omni4": BrigadeUnmaskingDetails(b, f); break;
                case "1.walker4": BrigadeNightEstuaryDetails(b, f); break;

                case "1.battlecruiser3": BrigadeBreakPulseDetails(b, f); break;
                case "1.battleship3": BrigadeQuietThunderDetails(b, f); break;
                case "1.carrier3": BrigadeSilentTenderDetails(d, b, f); break;
                case "1.cruiser2": BrigadeFlickerwakeDetails(b, f); break;
                case "1.destroyer2": BrigadeCutwaterDetails(b, f); break;
                case "1.frigate1": BrigadeWakehookDetails(b, f); break;
                case "1.missilesub3": BrigadeBlackTelegramDetails(b, f); break;
                case "1.mobilesonar2": BrigadeEchoKnotDetails(b, f); break;
                case "1.submarine1": BrigadeDrowseDetails(b, f); break;
                case "1.submarine2": BrigadeKeeningKnifeDetails(b, f); break;

                case "1.aaturret1": BrigadeAirSnareDetails(b, f); break;
                case "1.aaturret2": BrigadeWireCageDetails(b, f); break;
                case "1.aaturret3": BrigadeBrightNeedleDetails(b, f); break;
                case "1.air1": BrigadeAerieIDetails(d, b, f); break;
                case "1.air2hq": BrigadeAerieHQIIDetails(b, f); break;
                case "1.air2support": BrigadeAerieAnnexIIDetails(d, b, f); break;
                case "1.air3hq": BrigadeAerieHQIIIDetails(b, f); break;
                case "1.air3support": BrigadeAerieAnnexIIIDetails(b, f); break;
                case "1.antinuke3": BrigadeWideNeedleDetails(b, f); break;
                case "1.cell": BrigadeBroodCellDetails(d, b, f); break;
                case "1.energystore1": BrigadeFluxCacheDetails(b, f); break;
                case "1.fab2": BrigadeMatterStitchDetails(b, f); break;
                case "1.fab3": BrigadeMatterLoomDetails(b, f); break;
                case "1.gen1": BrigadeFluxSpindleIDetails(b, f); break;
                case "1.gen2": BrigadeFluxSpindleIIDetails(b, f); break;
                case "1.gen3": BrigadeFluxSpindleIIIDetails(b, f); break;
                case "1.howitzer3": BrigadeRivenMortarDetails(b, f); break;
                case "1.hydro1": BrigadeHeadwaterDetails(b, f); break;
                case "1.interceptor2": BrigadeBreakNeedleDetails(b, f); break;
                case "1.jammer2": BrigadeDeadAirDetails(b, f); break;
                case "1.land1": BrigadeAssemblyDenIDetails(b, f); break;
                case "1.land2hq": BrigadeAssemblyDenHQIIDetails(d, b, f); break;
                case "1.land2support": BrigadeAssemblyDenAnnexIIDetails(b, f); break;
                case "1.land3hq": BrigadeAssemblyDenHQIIIDetails(b, f); break;
                case "1.land3support": BrigadeAssemblyDenAnnexIIIDetails(d, b, f); break;
                case "1.massstore1": BrigadeHopperDetails(b, f); break;
                case "1.mex1": BrigadeSiltTapIDetails(b, f); break;
                case "1.mex2": BrigadeSiltTapIIDetails(b, f); break;
                case "1.mex3": BrigadeSiltTapIIIDetails(b, f); break;
                case "1.missile2": BrigadeThrowingHookDetails(b, f); break;
                case "1.naval1": BrigadeDeepBerthIDetails(d, b, f); break;
                case "1.naval2hq": BrigadeDeepBerthHQIIDetails(b, f); break;
                case "1.naval2support": BrigadeDeepBerthAnnexIIDetails(d, b, f); break;
                case "1.naval3hq": BrigadeDeepBerthHQIIIDetails(b, f); break;
                case "1.naval3support": BrigadeDeepBerthAnnexIIIDetails(b, f); break;
                case "1.omni3": BrigadeCounterveilDetails(b, f); break;
                case "1.radar1": BrigadeRasterSpikeDetails(b, f); break;
                case "1.radar2": BrigadeWideRasterDetails(b, f); break;
                case "1.shield2": BrigadeQuietCoverDetails(b, f); break;
                case "1.shield3": BrigadeSilenceVaultDetails(b, f); break;
                case "1.silo3": BrigadeMuteSiloDetails(b, f); break;
                case "1.sonar1": BrigadeEchoNodeDetails(b, f); break;
                case "1.sonar2": BrigadeEchoLatticeDetails(b, f); break;
                case "1.staging1": BrigadeRooftopBerthIDetails(b, f); break;
                case "1.staging2": BrigadeRooftopBerthIIDetails(b, f); break;
                case "1.station2": BrigadeStitchBayDetails(b, f); break;
                case "1.station3": BrigadeLoomBayDetails(b, f); break;
                case "1.stealth3": BrigadeSpindleVeilDetails(b, f); break;
                case "1.tidal2": BrigadeUndertowCellDetails(b, f); break;
                case "1.torpedo1": BrigadeWeedHookDetails(b, f); break;
                case "1.torpedo2": BrigadeSeaStitchDetails(b, f); break;
                case "1.turret1": BrigadeRaspDetails(b, f); break;
                case "1.turret2": BrigadeRazorCoilDetails(b, f); break;
                case "1.wall1": BrigadeMeshwallDetails(b, f); break;

                case "1.aa1": BrigadeWispnetDetails(b, f); break;
                case "1.aa2": BrigadeStitchDetails(b, f); break;
                case "1.aa3": BrigadeTripwireDetails(d, b, f); break;
                case "1.airengineer1": BrigadeThreaderIAirworksDetails(d, b, f); break;
                case "1.airengineer2": BrigadeThreaderIIAirworksDetails(d, b, f); break;
                case "1.airengineer3": BrigadeThreaderIIIAirworksDetails(d, b, f); break;
                case "1.arty1": BrigadeShrapnelKiteDetails(b, f); break;
                case "1.arty2": BrigadeDoglegDetails(b, f); break;
                case "1.engineer1": BrigadeThreaderIDetails(d, b, f); break;
                case "1.engineer2": BrigadeThreaderIIDetails(d, b, f); break;
                case "1.engineer3": BrigadeThreaderIIIDetails(d, b, f); break;
                case "1.heavy2": BrigadeGhostRamDetails(b, f); break;
                case "1.heavy3": BrigadeRakerDetails(d, b, f); break;
                case "1.mobilejammer2": BrigadeFalseFlagDetails(d, b, f); break;
                case "1.mobileradar2": BrigadeRasterDetails(d, b, f); break;
                case "1.mobileshield2": BrigadeSilkdomeDetails(d, b, f); break;
                case "1.navalengineer1": BrigadeThreaderILittoralDetails(b, f); break;
                case "1.navalengineer2": BrigadeThreaderIILittoralDetails(d, b, f); break;
                case "1.navalengineer3": BrigadeThreaderIIILittoralDetails(d, b, f); break;
                case "1.scout1": BrigadeLatchDetails(b, f); break;
                case "1.tank1": BrigadeNeedlebackDetails(b, f); break;
                case "1.tank2": BrigadeSkimbladeDetails(b, f); break;

                case "0.airradar2": GeuChannelEyeDetails(b, f); break;
                case "0.airscout1": GeuKiteglassDetails(b, f); break;
                case "0.airscout3": GeuGlacierDetails(b, f); break;
                case "0.bomber1": GeuIronDrizzleDetails(b, f); break;
                case "0.bomber3": GeuSkyTrestleDetails(b, f); break;
                case "0.fighter1": GeuSparDetails(b, f); break;
                case "0.fighter2": GeuWingrailDetails(b, f); break;
                case "0.fighter3": GeuVigilLanceDetails(b, f); break;
                case "0.gunship2": GeuCrossbraceDetails(b, f); break;
                case "0.navalbomber2": GeuHarborGullDetails(b, f); break;
                case "0.torpedobomber2": GeuDepthlineDetails(b, f); break;
                case "0.transport1": GeuTideSlingDetails(b, f); break;
                case "0.transport2": GeuGantryDetails(b, f); break;

                case "0.bastion4": GeuMarchingFoundryDetails(b, f); break;
                case "0.bomber4": GeuKingspanDetails(d, b, f); break;
                case "0.breakwater4": GeuBreakwaterForgeDetails(design, b, f); break;
                case "0.commander": GeuGrantCommandRigDetails(b, f); break;
                case "0.supergun4": GeuCopperRainDetails(b, f); break;

                case "0.battlecruiser3": GeuFortyFathomsDetails(b, f); break;
                case "0.battleship3": GeuHinterlandDetails(design, b, f); break;
                case "0.carrier3": GeuFleetTenderDetails(b, f); break;
                case "0.cruiser2": GeuChannelBastionDetails(design, b, f); break;
                case "0.destroyer2": GeuStonewakeDetails(b, f); break;
                case "0.frigate1": GeuCrossingGuardDetails(design, b, f); break;
                case "0.missilesub3": GeuUnseenSignalDetails(b, f); break;
                case "0.mobilesonar2": GeuListeningPostDetails(design, b, f); break;
                case "0.submarine1": GeuSounderDetails(b, f); break;
                case "0.submarine2": GeuLockjawDetails(b, f); break;

                case "0.aaturret1": GeuRoofHookDetails(b, f); break;
                case "0.aaturret2": GeuSkywardDetails(b, f); break;
                case "0.aaturret3": GeuCeilingRailDetails(b, f); break;
                case "0.air1": GeuFlightWorksIDetails(d, b, f); break;
                case "0.air2hq": GeuFlightWorksHQIIDetails(b, f); break;
                case "0.air2support": GeuFlightWorksAnnexIIDetails(b, f); break;
                case "0.air3hq": GeuFlightWorksHQIIIDetails(b, f); break;
                case "0.air3support": GeuFlightWorksAnnexIIIDetails(b, f); break;
                case "0.antinuke3": GeuOverwatchDetails(b, f); break;
                case "0.energystore1": GeuPowerBankDetails(b, f); break;
                case "0.fab2": GeuSinterPressDetails(b, f); break;
                case "0.fab3": GeuSinterCombineDetails(b, f); break;
                case "0.gen1": GeuDrumDynamoIDetails(b, f); break;
                case "0.gen2": GeuDrumDynamoIIDetails(b, f); break;
                case "0.gen3": GeuDrumDynamoIIIDetails(b, f); break;
                case "0.howitzer3": GeuHighBatteryDetails(b, f); break;
                case "0.hydro1": GeuFloodwheelDetails(b, f); break;
                case "0.interceptor2": GeuScreenCoilDetails(b, f); break;
                case "0.jammer2": GeuGhostMastDetails(b, f); break;
                case "0.land1": GeuFoundryIDetails(b, f); break;
                case "0.land2hq": GeuFoundryHQIIDetails(b, f); break;
                case "0.land2support": GeuFoundryAnnexIIDetails(b, f); break;
                case "0.land3hq": GeuFoundryHQIIIDetails(b, f); break;
                case "0.land3support": GeuFoundryAnnexIIIDetails(b, f); break;
                case "0.massstore1": GeuStockpileDetails(b, f); break;
                case "0.mex1": GeuDerrickIDetails(b, f); break;
                case "0.mex2": GeuDerrickIIDetails(b, f); break;
                case "0.mex3": GeuDerrickIIIDetails(b, f); break;
                case "0.missile2": GeuSignalPikeDetails(b, f); break;
                case "0.naval1": GeuTidalWharfIDetails(d, b, f); break;
                case "0.naval2hq": GeuTidalWharfHQIIDetails(d, b, f); break;
                case "0.naval2support": GeuTidalWharfAnnexIIDetails(b, f); break;
                case "0.naval3hq": GeuTidalWharfHQIIIDetails(d, b, f); break;
                case "0.naval3support": GeuTidalWharfAnnexIIIDetails(b, f); break;
                case "0.omni3": GeuFarSurveyDetails(b, f); break;
                case "0.radar1": GeuContactMastDetails(b, f); break;
                case "0.radar2": GeuRangeMastDetails(b, f); break;
                case "0.shield2": GeuFortDomeDetails(b, f); break;
                case "0.shield3": GeuHoldfastDetails(b, f); break;
                case "0.silo3": GeuLongDispatchDetails(b, f); break;
                case "0.sonar1": GeuSoundBuoyDetails(b, f); break;
                case "0.sonar2": GeuSoundArrayDetails(b, f); break;
                case "0.staging1": GeuServiceApronIDetails(b, f); break;
                case "0.staging2": GeuServiceApronIIDetails(b, f); break;
                case "0.station2": GeuMachineGantryDetails(b, f); break;
                case "0.station3": GeuIndustrialGantryDetails(b, f); break;
                case "0.stealth3": GeuBlanketDetails(b, f); break;
                case "0.tidal2": GeuDeepDynamoDetails(b, f); break;
                case "0.torpedo1": GeuCoastFangDetails(b, f); break;
                case "0.torpedo2": GeuHarborChainDetails(b, f); break;
                case "0.turret1": GeuCoastPinDetails(b, f); break;
                case "0.turret2": GeuWatchFortDetails(b, f); break;
                case "0.wall1": GeuBreakwallDetails(b, f); break;

                case "0.aa1": GeuClearspanDetails(b, f); break;
                case "0.aa2": GeuAirgapDetails(b, f); break;
                case "0.aa3": GeuSkyblockDetails(b, f); break;
                case "0.airengineer1": GeuRivetIAirworksDetails(design, b, f); break;
                case "0.airengineer2": GeuRivetIIAirworksDetails(b, f); break;
                case "0.airengineer3": GeuRivetIIIAirworksDetails(design, b, f); break;
                case "0.arty1": GeuBarrowDetails(b, f); break;
                case "0.arty2": GeuRailCartDetails(b, f); break;
                case "0.engineer1": GeuRivetIDetails(design, b, f); break;
                case "0.engineer2": GeuRivetIIDetails(b, f); break;
                case "0.engineer3": GeuRivetIIIDetails(b, f); break;
                case "0.heavy2": GeuLockplateDetails(b, f); break;
                case "0.heavy3": GeuStoneRegimentDetails(b, f); break;
                case "0.mobilejammer2": GeuCrosswireDetails(b, f); break;
                case "0.mobileradar2": GeuFarwatchDetails(b, f); break;
                case "0.mobileshield2": GeuQuartermasterDetails(b, f); break;
                case "0.navalengineer1": GeuRivetILittoralDetails(design, b, f); break;
                case "0.navalengineer2": GeuRivetIILittoralDetails(design, b, f); break;
                case "0.navalengineer3": GeuRivetIIILittoralDetails(design, b, f); break;
                case "0.scout1": GeuWaymarkDetails(b, f); break;
                case "0.tank1": GeuHearthDetails(b, f); break;
                case "0.tank2": GeuMarshlineDetails(b, f); break;

                case "2.airradar2": IskurFarpointDetails(b, f); break;
                case "2.airscout1": IskurLensbirdDetails(b, f); break;
                case "2.airscout3": IskurNeedleglassDetails(b, f); break;
                case "2.bomber1": IskurParallaxDetails(b, f); break;
                case "2.bomber3": IskurNarrowcastDetails(b, f); break;
                case "2.fighter1": IskurIsoclineDetails(b, f); break;
                case "2.fighter2": IskurIsofoilDetails(b, f); break;
                case "2.fighter3": IskurCausticRayDetails(b, f); break;
                case "2.gunship2": IskurPrismDartDetails(b, f); break;
                case "2.navalbomber2": IskurCrestDiverDetails(b, f); break;
                case "2.torpedobomber2": IskurMeniscusDetails(design, b, f); break;
                case "2.transport1": IskurLifterDetails(b, f); break;
                case "2.transport2": IskurHexframeDetails(b, f); break;

                case "2.ark4": IskurFloatingMeridianDetails(b, f); break;
                case "2.commander": IskurLatticeEnvoyDetails(b, f); break;
                case "2.flyingcarrier4": IskurSunlineDetails(d, b, f); break;
                case "2.silo4": IskurSkylineRelayDetails(b, f); break;
                case "2.supergun4": IskurMeridianDriverDetails(b, f); break;

                case "2.battlecruiser3": IskurPaleCurrentDetails(b, f); break;
                case "2.battleship3": IskurPrizeAngleDetails(b, f); break;
                case "2.carrier3": IskurLongBeamDetails(d, b, f); break;
                case "2.cruiser2": IskurSextantDetails(b, f); break;
                case "2.destroyer2": IskurShelfWalkerDetails(b, f); break;
                case "2.frigate1": IskurRillKnifeDetails(b, f); break;
                case "2.missilesub3": IskurLowMeridianDetails(b, f); break;
                case "2.mobilesonar2": IskurHydrolineDetails(b, f); break;
                case "2.submarine1": IskurBlindAngleDetails(b, f); break;
                case "2.submarine2": IskurGhostFoilDetails(b, f); break;

                case "2.aaturret1": IskurStarPinDetails(b, f); break;
                case "2.aaturret2": IskurStarPointDetails(b, f); break;
                case "2.aaturret3": IskurNorthStarDetails(b, f); break;
                case "2.air1": IskurSpindleIDetails(b, f); break;
                case "2.air2hq": IskurSpindleHQIIDetails(b, f); break;
                case "2.air2support": IskurSpindleAnnexIIDetails(b, f); break;
                case "2.air3hq": IskurSpindleHQIIIDetails(d, b, f); break;
                case "2.air3support": IskurSpindleAnnexIIIDetails(d, b, f); break;
                case "2.antinuke3": IskurAegisLensDetails(b, f); break;
                case "2.energystore1": IskurCapacitorRackDetails(b, f); break;
                case "2.fab2": IskurLatticeForgeDetails(b, f); break;
                case "2.fab3": IskurGridCrucibleDetails(b, f); break;
                case "2.gen1": IskurLightCellIDetails(b, f); break;
                case "2.gen2": IskurLightCellIIDetails(b, f); break;
                case "2.gen3": IskurLightCellIIIDetails(b, f); break;
                case "2.howitzer3": IskurZenithGunDetails(b, f); break;
                case "2.hydro1": IskurWeirCellDetails(b, f); break;
                case "2.interceptor2": IskurCounterphaseDetails(b, f); break;
                case "2.jammer2": IskurFalsePrismDetails(b, f); break;
                case "2.land1": IskurKeelworksIDetails(b, f); break;
                case "2.land2hq": IskurKeelworksHQIIDetails(b, f); break;
                case "2.land2support": IskurKeelworksAnnexIIDetails(b, f); break;
                case "2.land3hq": IskurKeelworksHQIIIDetails(b, f); break;
                case "2.land3support": IskurKeelworksAnnexIIIDetails(b, f); break;
                case "2.massstore1": IskurBalanceVaultDetails(b, f); break;
                case "2.mex1": IskurVeinBoreIDetails(b, f); break;
                case "2.mex2": IskurVeinBoreIIDetails(b, f); break;
                case "2.mex3": IskurVeinBoreIIIDetails(b, f); break;
                case "2.missile2": IskurVectorCellDetails(b, f); break;
                case "2.naval1": IskurShoalYardIDetails(b, f); break;
                case "2.naval2hq": IskurShoalYardHQIIDetails(b, f); break;
                case "2.naval2support": IskurShoalYardAnnexIIDetails(b, f); break;
                case "2.naval3hq": IskurShoalYardHQIIIDetails(b, f); break;
                case "2.naval3support": IskurShoalYardAnnexIIIDetails(b, f); break;
                case "2.omni3": IskurTotalLensDetails(b, f); break;
                case "2.radar1": IskurSurveyLensDetails(b, f); break;
                case "2.radar2": IskurHorizonGlassDetails(b, f); break;
                case "2.shield2": IskurLensShieldDetails(b, f); break;
                case "2.shield3": IskurGreatFacetDetails(b, f); break;
                case "2.silo3": IskurAzimuthSiloDetails(b, f); break;
                case "2.sonar1": IskurDepthLensDetails(b, f); break;
                case "2.sonar2": IskurDepthGridDetails(b, f); break;
                case "2.staging1": IskurRunwayCellIDetails(b, f); break;
                case "2.staging2": IskurRunwayCellIIDetails(b, f); break;
                case "2.station2": IskurAuxiliaryLensDetails(b, f); break;
                case "2.station3": IskurArrayGantryDetails(b, f); break;
                case "2.stealth3": IskurBlankLensDetails(b, f); break;
                case "2.tidal2": IskurCurrentCoilDetails(b, f); break;
                case "2.torpedo1": IskurDepthPinDetails(b, f); break;
                case "2.torpedo2": IskurCounterdepthDetails(b, f); break;
                case "2.turret1": IskurOpticalPinDetails(b, f); break;
                case "2.turret2": IskurFarsightPinDetails(b, f); break;
                case "2.wall1": IskurFaceplateDetails(b, f); break;

                case "2.aa1": IskurReflexDetails(b, f); break;
                case "2.aa2": IskurGlintDetails(b, f); break;
                case "2.aa3": IskurDivergenceDetails(b, f); break;
                case "2.airengineer1": IskurCaliperIAirworksDetails(b, f); break;
                case "2.airengineer2": IskurCaliperIIAirworksDetails(b, f); break;
                case "2.airengineer3": IskurCaliperIIIAirworksDetails(b, f); break;
                case "2.arty1": IskurPrismDetails(b, f); break;
                case "2.arty2": IskurRuleOfThreeDetails(b, f); break;
                case "2.engineer1": IskurCaliperIDetails(b, f); break;
                case "2.engineer2": IskurCaliperIIDetails(b, f); break;
                case "2.engineer3": IskurCaliperIIIDetails(b, f); break;
                case "2.heavy2": IskurTrussLancerDetails(b, f); break;
                case "2.heavy3": IskurClockworkDetails(b, f); break;
                case "2.mobilejammer2": IskurScatterplateDetails(b, f); break;
                case "2.mobileradar2": IskurBerylEyeDetails(d, b, f); break;
                case "2.mobileshield2": IskurFacetDetails(b, f); break;
                case "2.navalengineer1": IskurCaliperILittoralDetails(d, b, f); break;
                case "2.navalengineer2": IskurCaliperIILittoralDetails(d, b, f); break;
                case "2.navalengineer3": IskurCaliperIIILittoralDetails(b, f); break;
                case "2.scout1": IskurPinlightDetails(b, f); break;
                case "2.tank1": IskurVaneDetails(b, f); break;
                case "2.tank2": IskurFoilDetails(b, f); break;

                case "3.airradar2": XebyllBrineSeerDetails(b, f); break;
                case "3.airscout1": XebyllEmberKiteDetails(b, f); break;
                case "3.airscout3": XebyllAshMothDetails(b, f); break;
                case "3.bomber1": XebyllWhelkDetails(b, f); break;
                case "3.bomber3": XebyllPitchCometDetails(b, f); break;
                case "3.fighter1": XebyllKilnSwiftDetails(b, f); break;
                case "3.fighter2": XebyllEmberWrenDetails(b, f); break;
                case "3.fighter3": XebyllSunAshDetails(b, f); break;
                case "3.gunship2": XebyllPumiceFinchDetails(b, f); break;
                case "3.navalbomber2": XebyllBrineMothDetails(b, f); break;
                case "3.torpedobomber2": XebyllNacreKiteDetails(b, f); break;
                case "3.transport1": XebyllKelpwingDetails(b, f); break;
                case "3.transport2": XebyllSootWhaleDetails(design, d, b, f); break;

                case "3.behemoth4": XebyllFurnaceCoilDetails(design, b, f); break;
                case "3.commander": XebyllSereRegentDetails(b, f); break;
                case "3.gunship4": XebyllScoriacCrownDetails(design, d, b, f); break;
                case "3.reactor4": XebyllLivingHearthDetails(b, f); break;
                case "3.walker4": XebyllWalkingCalderaDetails(b, f); break;

                case "3.battlecruiser3": XebyllSmeltstormDetails(b, f); break;
                case "3.battleship3": XebyllBlackCalderaDetails(design, b, f); break;
                case "3.carrier3": XebyllSootBroodDetails(b, f); break;
                case "3.cruiser2": XebyllCoilbackDetails(b, f); break;
                case "3.destroyer2": XebyllBlackSpumeDetails(design, b, f); break;
                case "3.frigate1": XebyllSiltfinDetails(design, b, f); break;
                case "3.missilesub3": XebyllAshBoroughDetails(b, f); break;
                case "3.mobilesonar2": XebyllTideEarDetails(b, f); break;
                case "3.submarine1": XebyllGutterEelDetails(b, f); break;
                case "3.submarine2": XebyllGlassEelDetails(b, f); break;

                case "3.aaturret1": XebyllCinderHookDetails(b, f); break;
                case "3.aaturret2": XebyllAshCatcherDetails(b, f); break;
                case "3.aaturret3": XebyllBurningHaloDetails(b, f); break;
                case "3.air1": XebyllAfarHatchIDetails(d, b, f); break;
                case "3.air2hq": XebyllAfarHatchHQIIDetails(b, f); break;
                case "3.air2support": XebyllAfarHatchAnnexIIDetails(b, f); break;
                case "3.air3hq": XebyllAfarHatchHQIIIDetails(b, f); break;
                case "3.air3support": XebyllAfarHatchAnnexIIIDetails(b, f); break;
                case "3.antinuke3": XebyllBrightGillDetails(b, f); break;
                case "3.energystore1": XebyllCoalCellDetails(b, f); break;
                case "3.fab2": XebyllCoalBloomDetails(b, f); break;
                case "3.fab3": XebyllPitchBloomDetails(b, f); break;
                case "3.gen1": XebyllBloomKilnIDetails(b, f); break;
                case "3.gen2": XebyllBloomKilnIIDetails(b, f); break;
                case "3.gen3": XebyllBloomKilnIIIDetails(b, f); break;
                case "3.howitzer3": XebyllAshMortarDetails(b, f); break;
                case "3.hydro1": XebyllHotSpringDetails(b, f); break;
                case "3.interceptor2": XebyllSnipNestDetails(b, f); break;
                case "3.jammer2": XebyllCrowCallerDetails(b, f); break;
                case "3.land1": XebyllScoriaryIDetails(d, b, f); break;
                case "3.land2hq": XebyllScoriaryHQIIDetails(d, b, f); break;
                case "3.land2support": XebyllScoriaryAnnexIIDetails(d, b, f); break;
                case "3.land3hq": XebyllScoriaryHQIIIDetails(b, f); break;
                case "3.land3support": XebyllScoriaryAnnexIIIDetails(b, f); break;
                case "3.massstore1": XebyllOreNodeDetails(b, f); break;
                case "3.mex1": XebyllOreMawIDetails(b, f); break;
                case "3.mex2": XebyllOreMawIIDetails(b, f); break;
                case "3.mex3": XebyllOreMawIIIDetails(b, f); break;
                case "3.missile2": XebyllSporeLanceDetails(b, f); break;
                case "3.naval1": XebyllBrineForgeIDetails(d, b, f); break;
                case "3.naval2hq": XebyllBrineForgeHQIIDetails(b, f); break;
                case "3.naval2support": XebyllBrineForgeAnnexIIDetails(d, b, f); break;
                case "3.naval3hq": XebyllBrineForgeHQIIIDetails(b, f); break;
                case "3.naval3support": XebyllBrineForgeAnnexIIIDetails(d, b, f); break;
                case "3.omni3": XebyllTernaryEyeDetails(b, f); break;
                case "3.radar1": XebyllSporeEyeDetails(b, f); break;
                case "3.radar2": XebyllBrittleEyeDetails(b, f); break;
                case "3.shield2": XebyllCloisterDetails(b, f); break;
                case "3.shield3": XebyllHaloRootDetails(b, f); break;
                case "3.silo3": XebyllRedBerthDetails(b, f); break;
                case "3.sonar1": XebyllGillDiscDetails(b, f); break;
                case "3.sonar2": XebyllGiltGillsDetails(b, f); break;
                case "3.staging1": XebyllNectarPoolIDetails(b, f); break;
                case "3.staging2": XebyllNectarPoolIIDetails(b, f); break;
                case "3.station2": XebyllHandrootDetails(b, f); break;
                case "3.station3": XebyllManyhandRootDetails(b, f); break;
                case "3.stealth3": XebyllSootScreenDetails(b, f); break;
                case "3.tidal2": XebyllBrineHeartDetails(b, f); break;
                case "3.torpedo1": XebyllBrineHookDetails(b, f); break;
                case "3.torpedo2": XebyllFangShoalDetails(b, f); break;
                case "3.turret1": XebyllBurnPitDetails(b, f); break;
                case "3.turret2": XebyllFireVentDetails(b, f); break;
                case "3.wall1": XebyllCinderwallDetails(b, f); break;

                case "3.aa3": XebyllCoalWaspDetails(b, f); break;
                case "3.airengineer1": XebyllKilnbackIAirworksDetails(b, f); break;
                case "3.airengineer2": XebyllKilnbackIIAirworksDetails(b, f); break;
                case "3.airengineer3": XebyllKilnbackIIIAirworksDetails(b, f); break;
                case "3.arty1": XebyllSporeSeederDetails(b, f); break;
                case "3.engineer1": XebyllKilnbackIDetails(b, f); break;
                case "3.engineer2": XebyllKilnbackIIDetails(b, f); break;
                case "3.engineer3": XebyllKilnbackIIIDetails(b, f); break;
                case "3.mobileradar2": XebyllCrestEarDetails(b, f); break;
                case "3.navalengineer1": XebyllKilnbackILittoralDetails(b, f); break;
                case "3.navalengineer2": XebyllKilnbackIILittoralDetails(b, f); break;
                case "3.navalengineer3": XebyllKilnbackIIILittoralDetails(b, f); break;
                case "3.scout1": XebyllHushlingDetails(b, f); break;
            }
        }
    }
}
