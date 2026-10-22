// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:0000; signature and types are provisional.
// Calls: [GDI::GETSTOCKOBJECT, USER::LOADICON, USER::REGISTERCLASS]
// Callers: [FUN_1000_0000]

void __cdecl16far FUN_1008_0000(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 local_1e;
  undefined2 local_1c;
  undefined2 local_1a;
  undefined2 local_18;
  undefined2 local_16;
  undefined2 local_14;
  undefined2 local_12;
  undefined2 local_10;
  undefined2 local_e;
  undefined2 local_c;
  undefined2 local_a;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    2
                       Offset:     00006380
                       Length:     3640
                       Min Alloc:  3640
                       Flags:      1d50
                           Code
                           Discardable
                           Moveable
                           Preload
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_1e = 0xb;
  local_1c = 0x19c;
  local_1a = 0x1000;
  local_18 = 0;
  local_16 = 0;
  local_14 = DAT_10d8_3d38;
  uVar2 = DAT_10d8_3d38;
  local_12 = LOADICON(unaff_CS,1,0);
  local_10 = 0;
  local_e = GETSTOCKOBJECT(0x32f0,0,uVar2);
  local_c = 0xb8;
  local_a = 0x10d8;
  local_8 = 0xb8;
  local_6 = 0x10d8;
  iVar1 = REGISTERCLASS(0x32f0,&local_1e);
  if (iVar1 != 0) {
    local_1c = 0xb72;
    local_1a = 0x1000;
    local_a = 0;
    local_c = 0;
    local_8 = 0xd4;
    local_6 = 0x10d8;
    local_12 = 0;
    local_e = 0;
    iVar1 = REGISTERCLASS(0x32f0,&local_1e);
    if (iVar1 != 0) {
      local_1c = 0x16d8;
      local_1a = 0x1000;
      local_a = 0;
      local_c = 0;
      local_8 = 0xdc;
      local_6 = 0x10d8;
      local_e = GETSTOCKOBJECT(0x32f0,0);
      iVar1 = REGISTERCLASS(0x32f0,&local_1e);
      if (iVar1 != 0) {
        local_1c = 0xfb4;
        local_1a = 0x1000;
        local_8 = 0xc0;
        local_6 = 0x10d8;
        iVar1 = REGISTERCLASS(0x32f0,&local_1e);
        if (iVar1 != 0) {
          local_1c = 0x176c;
          local_1a = 0x1000;
          local_8 = 200;
          local_6 = 0x10d8;
          iVar1 = REGISTERCLASS(0x32f0,&local_1e);
          if (iVar1 != 0) {
            local_1c = 0;
            local_1a = 0x10c0;
            local_8 = 0xe2;
            local_6 = 0x10d8;
            iVar1 = REGISTERCLASS(0x32f0,&local_1e);
            if (iVar1 != 0) {
              local_1c = 0;
              local_1a = 0x10c8;
              local_8 = 0xec;
              local_6 = 0x10d8;
              local_a = 0;
              local_c = 0;
              local_16 = 8;
              iVar1 = REGISTERCLASS(0x32f0,&local_1e);
              if (iVar1 != 0) {
                local_1c = 0x195e;
                local_1a = 0x1000;
                local_8 = 0xfc;
                local_6 = 0x10d8;
                local_16 = 0;
                iVar1 = REGISTERCLASS(0x32f0,&local_1e);
                if (iVar1 != 0) {
                  local_1c = 0x1302;
                  local_1a = 0x1018;
                  local_8 = 0x10a;
                  local_6 = 0x10d8;
                  local_16 = 6;
                  iVar1 = REGISTERCLASS(0x32f0,&local_1e);
                  if (iVar1 != 0) {
                    local_1c = 0xe0c;
                    local_1a = 0x1008;
                    local_8 = 0x102;
                    local_6 = 0x10d8;
                    local_16 = 0;
                    local_e = GETSTOCKOBJECT(0x32f0,4);
                    iVar1 = REGISTERCLASS(0x32f0,&local_1e);
                    if (iVar1 != 0) {
                      local_1c = 0x1d1a;
                      local_1a = 0x1070;
                      local_8 = 0x112;
                      local_6 = 0x10d8;
                      local_16 = 4;
                      local_e = GETSTOCKOBJECT(0x32f0,0);
                      iVar1 = REGISTERCLASS(0x32f0,&local_1e);
                      if (iVar1 != 0) {
                        local_1c = 0x2a74;
                        local_1a = 0x1008;
                        local_8 = 0x11c;
                        local_6 = 0x10d8;
                        local_16 = 0;
                        local_e = GETSTOCKOBJECT(0x32f0,0);
                        iVar1 = REGISTERCLASS(0x32f0,&local_1e);
                        if (iVar1 != 0) {
                          local_1c = 0x1248;
                          local_1a = 0x1000;
                          local_8 = 0xf4;
                          local_6 = 0x10d8;
                          local_e = GETSTOCKOBJECT(0x32f0,1);
                          REGISTERCLASS(0x32f0,&local_1e);
                        }
                      }
                    }
                  }
                }
              }
            }
          }
        }
      }
    }
  }
  return;
}


